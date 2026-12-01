namespace Imece.Domain.Growth;

/// <summary>
/// Ziyaretçinin hangi reklam / kanaldan geldiği (UTM parametreleri). Örnek bağlantı:
/// https://imece.com/?utm_source=facebook&amp;utm_medium=paid&amp;utm_campaign=orgu-grup-aralik
/// Ön yüz bu değerleri ilk girişte saklar ve her forma ekler ("first-touch attribution").
/// </summary>
public sealed record Attribution(string? Source, string? Medium, string? Campaign, string? Referrer)
{
    public static readonly Attribution Direct = new(null, null, null, null);

    public Attribution Normalize() => new(Clean(Source), Clean(Medium), Clean(Campaign), Clean(Referrer, 300));

    private static string? Clean(string? v, int max = 100)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        v = v.Trim().ToLowerInvariant();
        return v.Length > max ? v[..max] : v;
    }
}
