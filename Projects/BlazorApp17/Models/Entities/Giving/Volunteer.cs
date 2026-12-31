using System.ComponentModel.DataAnnotations;

namespace Entities;

public class Volunteer : BaseEntityCreated, IBaseEntity, IBaseEntityFirstAndLastName
{
    // Skaler özellikler
    public int Id { get; set; }

    [Required(ErrorMessage = "Gönüllü adı zorunludur.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Gönüllü adı 1-50 karakter olmalıdır.")]
    public string? FirstName { get; set; }
    [StringLength(50)]
    public string? LastName { get; set; }
    [Range(0, 1)]
    public byte Gender { get; set; }

    [Required(ErrorMessage = "Ekip seçimi zorunludur.")]
    public int? VolunteerTeamId { get; set; }

    [Display(Name = "Resim"), DataType(DataType.ImageUrl), Editable(false), StringLength(1024)]
    public string? ImagePath { get; set; }

    // Gezinme özellikleri
    public VolunteerTeam? VolunteerTeam { get; set; }

}
