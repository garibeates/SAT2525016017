using System.Globalization;
using Entities;

namespace Reports;

public sealed class VolunteerTeamReport(ReportRenderer renderer) : Report<VolunteerTeam>(renderer)
{
    public override string Title => "Seçilen ekipler";
    public override IReadOnlyList<ReportColumn<VolunteerTeam>> Columns { get; } =
    [
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Ekip", row => row.Name)
    ];
}
