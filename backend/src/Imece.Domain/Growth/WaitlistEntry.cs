using Imece.Domain.Common;
using Imece.Domain.Users;

namespace Imece.Domain.Growth;

/// <summary>
/// Açılış öncesi üretici ön kaydı. Bir hesap değildir: şifre, kimlik veya IBAN istenmez.
/// Amaç talebi ölçmek ve bölgede iş açıldığında haber vermektir.
/// Aynı numara tekrar kayıt olursa yeni kayıt açılmaz, mevcut kayıt güncellenir.
/// </summary>
public sealed class WaitlistEntry : AggregateRoot
{
    public string FullName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string City { get; private set; } = default!;
    /// <summary>Virgülle ayrılmış kategori listesi ("Örgü,Paketleme").</summary>
    public string Categories { get; private set; } = default!;
    public int WeeklyHours { get; private set; }
    public Guid? InterestedListingId { get; private set; }

    public string KvkkVersion { get; private set; } = default!;
    public DateTime ConsentAt { get; private set; }
    public string? ConsentIp { get; private set; }
    public DateTime? PhoneVerifiedAt { get; private set; }

    public string? UtmSource { get; private set; }
    public string? UtmMedium { get; private set; }
    public string? UtmCampaign { get; private set; }
    public string? Referrer { get; private set; }

    private WaitlistEntry() { }

    public static WaitlistEntry Join(string fullName, string phoneNumber, string city, IEnumerable<string> categories,
        int weeklyHours, Guid? interestedListingId, Attribution attribution, DateTime now, string? ip)
    {
        var entry = new WaitlistEntry { PhoneNumber = phoneNumber };
        entry.Update(fullName, city, categories, weeklyHours, interestedListingId, now, ip);
        entry.SetAttribution(attribution);
        return entry;
    }

    /// <summary>Aynı kişi tekrar formu doldurursa bilgileri güncellenir; ilk geldiği kaynak (attribution) korunur.</summary>
    public void Update(string fullName, string city, IEnumerable<string> categories, int weeklyHours,
        Guid? interestedListingId, DateTime now, string? ip)
    {
        var cats = categories.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();
        Guard.Against(cats.Count == 0, "waitlist.no_category", "En az bir iş türü seçin.");
        Guard.Against(weeklyHours is < 1 or > 80, "waitlist.invalid_hours", "Haftalık saat 1 ile 80 arasında olmalı.");

        FullName = fullName.Trim();
        City = city.Trim();
        Categories = string.Join(',', cats);
        WeeklyHours = weeklyHours;
        InterestedListingId = interestedListingId ?? InterestedListingId;
        KvkkVersion = ConsentVersions.Kvkk;
        ConsentAt = now;
        ConsentIp = ip;
    }

    public void MarkPhoneVerified(DateTime now) => PhoneVerifiedAt ??= now;

    private void SetAttribution(Attribution a)
    {
        a = a.Normalize();
        UtmSource = a.Source;
        UtmMedium = a.Medium;
        UtmCampaign = a.Campaign;
        Referrer = a.Referrer;
    }
}
