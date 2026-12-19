using Authorization;
using DbContexts;
using Entities;
using Logging;
using Microsoft.EntityFrameworkCore;

namespace FileStorage;
public sealed class VolunteerImageService(IDbContextFactory<XDbContext> factory,OperationAuthorization authorization,LogService log) : EntityImageService<Volunteer>
{
    public override string? GetPath(Volunteer entity)=>entity.ImagePath;
    public override void SetPath(Volunteer entity,string? path)=>entity.ImagePath=path;
    public override async Task<bool> SaveAsync(int id,string? imagePath,string? originalImagePath)
    {
        await authorization.RequireAdministratorAsync();
        if(imagePath is not null&&!imagePath.StartsWith("/uploads/images/",StringComparison.Ordinal))throw new InvalidOperationException("Geçersiz dosya yolu.");
        await using var db=await factory.CreateDbContextAsync();
        var count=await db.Volunteers.Where(x=>x.Id==id&&x.ImagePath==originalImagePath).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ImagePath,imagePath));
        if(count==1)await log.WriteAsync("Resim",$"Gönüllü #{id} resim yolu değişti.",category:"Volunteer");
        return count==1;
    }
}
