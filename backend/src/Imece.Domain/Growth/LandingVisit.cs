using Imece.Domain.Common;

namespace Imece.Domain.Growth;

/// <summary>
/// Anonim ziyaret kaydı: dönüşüm oranını (ziyaret → ön kayıt) kanal bazında hesaplamak için.
/// Kişisel veri tutulmaz: VisitorId tarayıcıda üretilen rastgele bir değerdir; IP saklanmaz.
/// </summary>
public sealed class LandingVisit : Entity
{
    public string VisitorId { get; private set; } = default!;
    public string Path { get; private set; } = default!;
    public DateTime VisitedAt { get; private set; }
    public string? UtmSource { get; private set; }
    public string? UtmMedium { get; private set; }
    public string? UtmCampaign { get; private set; }
    public string? Referrer { get; private set; }

    private LandingVisit() { }

    public static LandingVisit Record(string visitorId, string path, Attribution attribution, DateTime now)
    {
        var a = attribution.Normalize();
        return new LandingVisit
        {
            VisitorId = visitorId.Length > 64 ? visitorId[..64] : visitorId,
            Path = path.Length > 200 ? path[..200] : path,
            VisitedAt = now,
            UtmSource = a.Source,
            UtmMedium = a.Medium,
            UtmCampaign = a.Campaign,
            Referrer = a.Referrer
        };
    }
}
