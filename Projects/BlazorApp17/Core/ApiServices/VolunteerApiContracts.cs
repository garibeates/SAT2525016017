using System.ComponentModel.DataAnnotations;

namespace ApiServices;

public class VolunteerApiInput
{
    [Required, StringLength(50)]
    public string? FirstName { get; set; }

    [StringLength(50)]
    public string? LastName { get; set; }
    [Range(0, 1)]
    public byte Gender { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? VolunteerTeamId { get; set; }
}

public sealed class VolunteerApiRow : VolunteerApiInput
{
    public int Id { get; set; }
    public string? ImagePath { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedDateTime { get; set; }
}

public sealed record VolunteerTeamApiRow(int Id, string? Name);
