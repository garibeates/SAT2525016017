using Entities;
namespace Reports;
public sealed class DonationReport(ReportRenderer renderer) : Report<Donation>(renderer)
{
    public override string Title => "Gönüllü ve Bağış Yönetimi - Bağış Dökümü (Demo)";
    public override IReadOnlyList<ReportColumn<Donation>> Columns { get; } =
    [
        new("Makbuz",x=>x.Receipt?.Number),new("Bağışçı",x=>x.Donor?.Name),new("Kampanya",x=>x.Campaign?.Name),
        new("Tür",x=>x.Kind==DonationKind.Cash?"Nakdi":"Ayni"),new("Tutar TL / Miktar",x=>x.Kind==DonationKind.Cash?x.Amount.ToString("N2"):$"{x.Quantity:N2} {x.Unit}"),
        new("Durum",x=>x.Status switch{DonationStatus.Approved=>"Onaylı",DonationStatus.Cancelled=>"İptal",_=>"Beklemede"})
    ];
}
