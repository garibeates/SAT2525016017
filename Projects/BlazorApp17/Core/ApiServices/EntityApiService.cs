using Authorization;
using DbModels;
using Entities;
using Enums;

namespace ApiServices;

public abstract class EntityApiService<TEntity, TInput, TRow>(
    ApiService api,
    OperationAuthorization authorization,
    EntityApiDefinition<TEntity, TInput, TRow> definition)
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    protected ApiService Api => api;
    protected OperationAuthorization Authorization => authorization;

    public async Task GetItemsAsync(IDbModel<TEntity> model)
    {
        if (model.IsBusy)
        {
            return;
        }

        model.IsBusy = true;
        model.Message = null;
        model.IsError = false;
        try
        {
            await authorization.RequireAdministratorAsync();
            await ReadAsync(model);
        }
        catch (Exception ex)
        {
            if (!model.HasChanges)
            {
                model.Items.Clear();
                model.Pagination.TotalPageCount = 0;
                model.Pagination.TotalRecordCount = 0;
            }
            model.IsError = true;
            model.Message = ex.Message;
        }
        finally
        {
            model.IsBusy = false;
        }
    }

    public async Task SetItemsAsync(IDbModel<TEntity> model)
    {
        if (model.IsBusy || !model.HasChanges)
        {
            return;
        }

        model.IsBusy = true;
        model.IsError = false;
        model.Message = null;
        var saved = false;
        int[] savedIds = [];
        try
        {
            await authorization.RequireAdministratorAsync();
            var changes = model.Items
                .Where(row => row.Operation.HasValue)
                .Select(row => Change(row.Item, row.Operation!.Value))
                .ToArray();

            var result = await api.PostAsync<ApiResult>(definition.Route + "/batch", changes);
            saved = true;
            savedIds = result.Ids;
            // A confirmed HTTP response must not be sent twice, even if the reload fails.
            model.Items.Clear();
            if (savedIds.Length != changes.Length || savedIds.Any(id => id <= 0))
                throw new InvalidOperationException("API kayıt kimliklerini döndürmedi.");
            var changedIds = changes.Select((change, i) => new { change.Operation, Id = savedIds[i] })
                .Where(row => row.Operation != Operation.Delete).Select(row => row.Id).ToArray();
            // Verify INSERT/UPDATE with an independent GET request against the same API.
            foreach (var id in changedIds)
            {
                var row = await api.GetAsync<TRow>(definition.Route + "/" + id);
                if (definition.EntityFromRow(row).Id != id)
                    throw new InvalidOperationException($"API kaydı doğrulanamadı: Id {id}.");
            }
            foreach (var deleted in changes.Select((change, i) => new { change.Operation, Id = savedIds[i] })
                         .Where(row => row.Operation == Operation.Delete))
            {
                try
                {
                    await api.GetAsync<TRow>(definition.Route + "/" + deleted.Id);
                    throw new InvalidOperationException($"Silinen kayit hala okunuyor: Id {deleted.Id}.");
                }
                catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { }
            }
            if (changes.Any(change => change.Operation == Operation.Insert))
            {
                // An old ID/name filter or page must not hide the newly saved row.
                model.Where.Clear();
                model.Pagination.PageNumber = 1;
                model.Pagination.OrderBy = "Id DESC";
            }
            await ReadAsync(model);
            if (changedIds.Length == 1 && !model.Items.Any(row => row.Item.Id == changedIds[0]))
            {
                model.Where.Clear();
                model.Where["Id"] = changedIds[0].ToString(System.Globalization.CultureInfo.InvariantCulture);
                model.Pagination.PageNumber = 1;
                await ReadAsync(model);
            }
            model.Message = $"API: {result.Message} Id: {string.Join(", ", savedIds)}";
        }
        catch (Exception ex)
        {
            model.IsError = true;
            model.Message = saved
                ? $"API kaydı tamamlandı (Id: {string.Join(", ", savedIds)}); doğrulama/liste yenileme başarısız. Tekrar eklemeyin; listeyi yenileyin. " + ex.Message
                : ex.Message;
        }
        finally
        {
            model.IsBusy = false;
        }
    }

    private async Task ReadAsync(IDbModel<TEntity> model)
    {
        var query = new ApiQuery
        {
            PageNumber = model.Pagination.PageNumber,
            PageSize = model.Pagination.PageSize,
            OrderBy = model.Pagination.OrderBy,
            Where = new Dictionary<string, string>(model.Where)
        };
        var page = await api.PostAsync<ApiPage<TRow>>(definition.Route + "/query", query);

        model.Items = page.Items
            .Select(row => new DbItem<TEntity>(definition.EntityFromRow(row)))
            .ToList();
        model.Pagination.PageNumber = page.PageNumber;
        model.Pagination.TotalRecordCount = page.TotalRecordCount;
        model.Pagination.TotalPageCount = page.TotalPageCount;
    }

    public async Task<TEntity> GetAsync(int id)
    {
        await authorization.RequireAdministratorAsync();
        var row = await api.GetAsync<TRow>(definition.Route + "/" + id);
        return definition.EntityFromRow(row);
    }

    public async Task<ApiResult> SaveAsync(TEntity entity, Operation operation)
    {
        await authorization.RequireAdministratorAsync();
        if (operation == Operation.Insert)
        {
            return await api.PostAsync<ApiResult>(definition.Route, definition.Input(entity));
        }

        return await api.PostAsync<ApiResult>(definition.Route + "/batch", new[]
        {
            Change(entity, operation)
        });
    }

    private ApiChange<TInput> Change(TEntity entity, Operation operation) => new()
    {
        Id = operation == Operation.Insert ? 0 : entity.Id,
        Operation = operation,
        Value = operation == Operation.Delete ? null : definition.Input(entity)
    };
}
