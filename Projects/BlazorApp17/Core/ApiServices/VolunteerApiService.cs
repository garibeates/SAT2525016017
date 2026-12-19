using Authorization;
using Entities;

namespace ApiServices;

public sealed class VolunteerApiService(
    ApiService api,
    OperationAuthorization authorization,
    VolunteerApiDefinition definition)
    : EntityApiService<Volunteer, VolunteerApiInput, VolunteerApiRow>(api, authorization, definition)
{
    // Gönüllü formuna özel ekip seçenekleri.
    public async Task<VolunteerTeamApiRow[]> GetVolunteerTeamsAsync()
    {
        await Authorization.RequireAdministratorAsync();
        return await Api.GetAsync<VolunteerTeamApiRow[]>(definition.Route + "/volunteerteams");
    }
}
