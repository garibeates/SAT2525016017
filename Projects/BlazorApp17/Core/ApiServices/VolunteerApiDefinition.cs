using Entities;

namespace ApiServices;

public sealed class VolunteerApiDefinition : EntityApiDefinition<Volunteer, VolunteerApiInput, VolunteerApiRow>
{
    public const string RoutePath = "api/volunteers";
    public override string Route => RoutePath;


    public override string SearchField => nameof(Volunteer.FirstName);
    public override IReadOnlyList<string> Fields { get; } =
    [nameof(Volunteer.Id), nameof(Volunteer.FirstName), nameof(Volunteer.LastName), nameof(Volunteer.Gender), nameof(Volunteer.VolunteerTeamId)];

    public override VolunteerApiInput Input(Volunteer entity) => new()
    {
        FirstName = entity.FirstName,
        LastName = entity.LastName,
        Gender = entity.Gender,
        VolunteerTeamId = entity.VolunteerTeamId
    };

    public override Volunteer Entity(VolunteerApiInput input) => new()
    {
        FirstName = input.FirstName,
        LastName = input.LastName,
        Gender = input.Gender,
        VolunteerTeamId = input.VolunteerTeamId
    };

    public override Volunteer EntityFromRow(VolunteerApiRow row) => new()
    {
        Id = row.Id,
        FirstName = row.FirstName,
        LastName = row.LastName,
        Gender = row.Gender,
        VolunteerTeamId = row.VolunteerTeamId,
        ImagePath = row.ImagePath,
        CreatedBy = row.CreatedBy,
        CreatedDateTime = row.CreatedDateTime
    };

    public override VolunteerApiRow Row(Volunteer entity) => new()
    {
        Id = entity.Id,
        FirstName = entity.FirstName,
        LastName = entity.LastName,
        Gender = entity.Gender,
        VolunteerTeamId = entity.VolunteerTeamId,
        ImagePath = entity.ImagePath,
        CreatedBy = entity.CreatedBy,
        CreatedDateTime = entity.CreatedDateTime
    };
}
