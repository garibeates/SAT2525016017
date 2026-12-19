using ApiServices;
using DbProviders;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controllers;

[Authorize(Roles="SystemAdmin")]
[ApiController, Route(VolunteerApiDefinition.RoutePath)]
public sealed class VolunteersController(
    IDbProvider<Volunteer> provider,
    IDbProvider<VolunteerTeam> volunteerteams,
    VolunteerApiDefinition definition)
    : EntityApiController<Volunteer, VolunteerApiInput, VolunteerApiRow>(provider, definition)
{
    [HttpGet("volunteerteams")]
    public async Task<ActionResult<VolunteerTeamApiRow[]>> VolunteerTeams()
    {
        try
        {
            var rows = await DbReader.ReadAllAsync(volunteerteams);
            return Ok(rows.Select(row => new VolunteerTeamApiRow(row.Id, row.Name)).ToArray());
        }
        catch (InvalidOperationException)
        {
            return Problem("Ekipler okunamadı.");
        }
    }
}
