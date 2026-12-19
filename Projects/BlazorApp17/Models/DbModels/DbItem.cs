using Enums;

namespace DbModels;

public sealed class DbItem<T>(T item, bool isNew = false)
{
    public T Item { get; set; } = item;
    public T? Original { get; } = isNew ? default : item;
    public bool Selected { get; set; } = isNew;
    public Operation? Operation { get; set; } =
        isNew ? Enums.Operation.Insert : null;
}


// DbModel satırlarının geçici düzenleme ve seçim durumu; DbProvider EF Core üzerinden kayıt yapar.
