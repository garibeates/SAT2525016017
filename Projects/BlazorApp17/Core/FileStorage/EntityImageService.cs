using Entities;
namespace FileStorage;

// EF Core üzerinden ilgili kaydın yalnız resim yolu güncellenir.
public abstract class EntityImageService<T> where T:IBaseEntity
{
    public abstract string? GetPath(T entity);
    public abstract void SetPath(T entity,string? path);
    public abstract Task<bool> SaveAsync(int id,string? imagePath,string? originalImagePath);
}
