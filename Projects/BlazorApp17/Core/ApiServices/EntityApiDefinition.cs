using DbModels;
using Entities;

namespace ApiServices;

// Veri erişim kuralları ve yazılabilir alanlar sunucu tarafında tanımlanır; istemciden alınmaz.
public abstract class EntityApiDefinition<TEntity, TInput, TRow>
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    public abstract string Route { get; }
    public abstract string SearchField { get; }
    public abstract IReadOnlyList<string> Fields { get; }
    public abstract TInput Input(TEntity entity);
    public abstract TEntity Entity(TInput input);
    public abstract TEntity EntityFromRow(TRow row);
    public abstract TRow Row(TEntity entity);

    public DbModel<TEntity> CreateModel() => new();
}
