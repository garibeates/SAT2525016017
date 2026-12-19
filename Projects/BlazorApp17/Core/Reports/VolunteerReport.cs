using System.Globalization;

namespace Reports;

public sealed class VolunteerReport(ReportRenderer renderer) : Report<VolunteerReportRow>(renderer)
{
    public override string Title => "Seçilen gönüllüler";
    public override IReadOnlyList<ReportColumn<VolunteerReportRow>> Columns { get; } =
    [
        new("Resim", row => row.ImagePath, 56, IsImage: true),
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Ad", row => row.FirstName),
        new("Soyad", row => row.LastName),
        new("Ekip", row => row.VolunteerTeamName)
    ];
}
