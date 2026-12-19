using System.ComponentModel.DataAnnotations;

namespace Entities;

public class VolunteerTeam : BaseEntityCreated, IBaseEntity, IBaseEntityName
{
    // Skaler özellikler
    public int Id { get; set; }

    [Required(ErrorMessage = "Ekip adı zorunludur.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Ekip adı 1-100 karakter olmalıdır.")]
    public string? Name { get; set; }

    // Gezinme özellikleri
    public List<Volunteer> Volunteers { get; set; } = [];


    // Metotlar
    public override string ToString() => $"{Id} - {Name}";

}
