using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using DbContexts;
using DbModels;
using Entities;
using Enums;
using Logging;
using Charts;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace DbProviders;

// Yalnız EF Core: filtre, sıralama ve sayfalama SQL Server'a LINQ olarak gönderilir.
// Ortak XFilter/XSort/XPager/XTable bileşenleri aynı DbModel arayüzünü kullanır.
public sealed class DbProvider<T>(IDbContextFactory<XDbContext> factory,
    LogService log, AuthenticationStateProvider authentication, Microsoft.AspNetCore.Http.IHttpContextAccessor httpContext) : IDbProvider<T> where T : class
{
    public async Task GetItemsAsync(IDbModel<T> model)
    {
        model.IsBusy=true;
        try { await ReadAsync(model); model.IsError=false; model.Message=null; }
        catch(InvalidOperationException ex){ model.IsError=true;model.Message=ex.Message; }
        catch {model.IsError=true;model.Message="Kayıtlar okunamadı.";}
        finally{model.IsBusy=false;}
    }

    private async Task ReadAsync(IDbModel<T> model)
    {
        await using var db=await factory.CreateDbContextAsync();
        var order=model.Pagination.OrderBy.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        var field=order.FirstOrDefault()??"Id";
        var desc=order.Length>1 && order[1].Equals("DESC",StringComparison.OrdinalIgnoreCase);
        if(typeof(T)==typeof(Volunteer))
        {
            IQueryable<Volunteer> query=db.Volunteers.AsNoTracking();
            if(model.Where.TryGetValue("Id",out var rawId)){var ids=Numbers(rawId);query=query.Where(x=>ids.Contains(x.Id));}
            if(model.Where.TryGetValue("FirstName",out var first))query=Text(query,x=>x.FirstName,first);
            if(model.Where.TryGetValue("LastName",out var last))query=Text(query,x=>x.LastName,last);
            if(model.Where.TryGetValue("Gender",out var gender)){var values=Numbers(gender);query=query.Where(x=>values.Contains((int)x.Gender));}
            if(model.Where.TryGetValue("VolunteerTeamId",out var team)){var values=Numbers(team);query=query.Where(x=>x.VolunteerTeamId.HasValue&&values.Contains(x.VolunteerTeamId.Value));}
            IOrderedQueryable<Volunteer> sorted=field switch {
                "FirstName"=>desc?query.OrderByDescending(x=>x.FirstName):query.OrderBy(x=>x.FirstName),
                "LastName"=>desc?query.OrderByDescending(x=>x.LastName):query.OrderBy(x=>x.LastName),
                "Gender"=>desc?query.OrderByDescending(x=>x.Gender):query.OrderBy(x=>x.Gender),
                "VolunteerTeamId"=>desc?query.OrderByDescending(x=>x.VolunteerTeamId):query.OrderBy(x=>x.VolunteerTeamId),
                _=>desc?query.OrderByDescending(x=>x.Id):query.OrderBy(x=>x.Id)
            };
            await Page(model,sorted.ThenBy(x=>x.Id));
        }
        else if(typeof(T)==typeof(VolunteerTeam))
        {
            IQueryable<VolunteerTeam> query=db.VolunteerTeams.AsNoTracking();
            if(model.Where.TryGetValue("Id",out var id)){var ids=Numbers(id);query=query.Where(x=>ids.Contains(x.Id));}
            if(model.Where.TryGetValue("Name",out var name))query=Text(query,x=>x.Name,name);
            IOrderedQueryable<VolunteerTeam> sorted=field=="Name"?(desc?query.OrderByDescending(x=>x.Name):query.OrderBy(x=>x.Name)):(desc?query.OrderByDescending(x=>x.Id):query.OrderBy(x=>x.Id));
            await Page(model,sorted.ThenBy(x=>x.Id));
        }
        else if(typeof(T)==typeof(ChartRow))
        {
            var teams=await db.VolunteerTeams.AsNoTracking().OrderBy(x=>x.Name).ToArrayAsync();
            var counts=await db.Volunteers.AsNoTracking().GroupBy(x=>new{x.VolunteerTeamId,x.Gender}).Select(g=>new{g.Key.VolunteerTeamId,g.Key.Gender,Count=g.Count()}).ToListAsync();
            var rows=teams.SelectMany(team=>new byte[]{0,1}.Select(g=>new ChartRow{Category=team.Name??"",SeriesName=g==0?"Erkek":"Kadın",Value=counts.FirstOrDefault(x=>x.VolunteerTeamId==team.Id&&x.Gender==g)?.Count??0})).Cast<T>().ToList();
            model.Items=rows.Select(x=>new DbItem<T>(x)).ToList();model.Pagination.TotalRecordCount=rows.Count;model.Pagination.TotalPageCount=rows.Count==0?0:1;model.Pagination.PageNumber=1;
        }
        else throw new InvalidOperationException("Bu veri türü desteklenmiyor.");
    }
    private static async Task Page<TEntity>(IDbModel<T> model,IQueryable<TEntity> query) where TEntity:class
    {
        var p=model.Pagination;p.PageSize=Math.Clamp(p.PageSize,1,1000);p.TotalRecordCount=await query.CountAsync();
        p.TotalPageCount=(int)Math.Ceiling((double)p.TotalRecordCount/p.PageSize);
        p.PageNumber=Math.Clamp(p.PageNumber,1,Math.Max(1,p.TotalPageCount));
        var rows=await query.Skip((p.PageNumber-1)*p.PageSize).Take(p.PageSize).ToListAsync();
        model.Items=rows.Cast<T>().Select(x=>new DbItem<T>(x)).ToList();
    }
    private static int[] Numbers(string value)
    {
        var result=new HashSet<int>();
        foreach(var part in value.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
        {
            var range=part.Split('-',StringSplitOptions.TrimEntries);
            if(range.Length==1&&int.TryParse(range[0],out var id)&&id>=0)result.Add(id);
            else if(range.Length==2&&int.TryParse(range[0],out var start)&&int.TryParse(range[1],out var end)&&start>=0&&end>=start&&(long)end-start<=999)
            {
                for(long n=start;n<=end;n++)result.Add((int)n);
            }
            else throw new InvalidOperationException("Sayısal filtreyi örneğin 1,3,5-8 biçiminde girin.");
            if(result.Count>1000)throw new InvalidOperationException("En çok 1000 filtre değeri seçin.");
        }
        return result.ToArray();
    }
    private static IQueryable<TEntity> Text<TEntity>(IQueryable<TEntity> query,Expression<Func<TEntity,string?>> selector,string text)
    {
        var terms=text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Take(20).ToArray();
        if(terms.Length==0)return query;
        var property=selector.Body;Expression body=Expression.Constant(false);
        var method=typeof(string).GetMethod(nameof(string.Contains),[typeof(string)])!;
        foreach(var term in terms)
        {
            var test=Expression.AndAlso(Expression.NotEqual(property,Expression.Constant(null,typeof(string))),Expression.Call(property,method,Expression.Constant(term)));
            body=Expression.OrElse(body,test);
        }
        return query.Where(Expression.Lambda<Func<TEntity,bool>>(body,selector.Parameters));
    }
    public async Task SetItemsAsync(IDbModel<T> model)
    {
        if(model.IsBusy||!model.HasChanges)return;
        model.IsBusy=true;model.IsError=false;model.Message=null;
        try
        {
            var changes=model.Items.Where(x=>x.Operation.HasValue).ToArray();
            string by=httpContext.HttpContext?.User.Identity?.Name ?? "Yönetici";
            try{by=(await authentication.GetAuthenticationStateAsync()).User.Identity?.Name??by;}catch{}
            await using var db=await factory.CreateDbContextAsync();
            await using var tx=await db.Database.BeginTransactionAsync();
            var persisted = new List<(IBaseEntity Source, IBaseEntity Saved)>();
            foreach(var change in changes)
            {
                if(change.Item is Volunteer v)
                    persisted.Add((v, await SaveVolunteer(db,v,change.Operation!.Value,by)));
                else if(change.Item is VolunteerTeam t)
                    persisted.Add((t, await SaveTeam(db,t,change.Operation!.Value,by)));
                else throw new InvalidOperationException("Bu veri türü düzenlenemez.");
            }
            await db.SaveChangesAsync();await tx.CommitAsync();
            // SQL IDENTITY values are available after SaveChanges. Return them to the API
            // only after commit; failed inserts must not acquire a successful identity.
            foreach (var pair in persisted) pair.Source.Id = pair.Saved.Id;
            model.Items.Clear();
            await log.WriteAsync("Kaydet",$"{typeof(T).Name}: {changes.Length} kayıt",category:typeof(T).Name);
            try {await ReadAsync(model);model.Message=$"{changes.Length} işlem veritabanına kaydedildi.";}
            catch{model.Message="Kayıt tamamlandı; listeyi yenileyin.";}
        }
        catch(ValidationException ex){model.IsError=true;model.Message=ex.Message;}
        catch(InvalidOperationException ex){model.IsError=true;model.Message=ex.Message;}
        catch(DbUpdateException){model.IsError=true;model.Message="Kayıt yapılamadı. Bağlı kayıtlar silinemez; alanları kontrol edin.";}
        catch{model.IsError=true;model.Message="Kayıt yapılamadı.";}
        finally{model.IsBusy=false;}
    }
    private static async Task<Volunteer> SaveVolunteer(XDbContext db,Volunteer item,Operation op,string by)
    {
        if(op==Operation.Delete)
        {
            var row=await db.Volunteers.FindAsync(item.Id)??throw new InvalidOperationException("Gönüllü bulunamadı.");
            db.Volunteers.Remove(row);return row;
        }
        Validator.ValidateObject(item,new ValidationContext(item),true);
        if(item.Gender>1||!await db.VolunteerTeams.AnyAsync(x=>x.Id==item.VolunteerTeamId))throw new InvalidOperationException("Geçerli cinsiyet ve ekip seçin.");
        if(op==Operation.Insert)
        {
            var row = new Volunteer{FirstName=item.FirstName,LastName=item.LastName,Gender=item.Gender,VolunteerTeamId=item.VolunteerTeamId,CreatedBy=by,CreatedDateTime=DateTime.Now};
            db.Volunteers.Add(row);
            return row;
        }
        else if(op==Operation.Update)
        {
            var row=await db.Volunteers.FindAsync(item.Id)??throw new InvalidOperationException("Gönüllü bulunamadı.");
            row.FirstName=item.FirstName;row.LastName=item.LastName;row.Gender=item.Gender;row.VolunteerTeamId=item.VolunteerTeamId;
            return row;
        }
        else throw new InvalidOperationException("Geçersiz işlem.");
    }
    private static async Task<VolunteerTeam> SaveTeam(XDbContext db,VolunteerTeam item,Operation op,string by)
    {
        if(op==Operation.Delete){var row=await db.VolunteerTeams.FindAsync(item.Id)??throw new InvalidOperationException("Ekip bulunamadı.");db.VolunteerTeams.Remove(row);return row;}
        Validator.ValidateObject(item,new ValidationContext(item),true);
        if(op==Operation.Insert)
        {
            var row = new VolunteerTeam{Name=item.Name,CreatedBy=by,CreatedDateTime=DateTime.Now};
            db.VolunteerTeams.Add(row);
            return row;
        }
        else if(op==Operation.Update){var row=await db.VolunteerTeams.FindAsync(item.Id)??throw new InvalidOperationException("Ekip bulunamadı.");row.Name=item.Name;return row;}
        else throw new InvalidOperationException("Geçersiz işlem.");
    }
}
