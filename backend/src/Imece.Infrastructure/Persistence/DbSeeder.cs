using Imece.Application.Abstractions;
using Imece.Domain.Files;
using Imece.Domain.Listings;
using Imece.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Imece.Infrastructure.Persistence;

/// <summary>Geliştirme / demo verisi. Yalnızca Development ortamında çalışır; kullanıcılar ve ilanlar boş veritabanına bir kez yüklenir.</summary>
public sealed class DbSeeder(AppDbContext db, IPasswordHasher hasher, ISensitiveDataProtector protector, IClock clock,
    IFileStorage storage, ILogger<DbSeeder> logger)
{
    private sealed record SampleImage(string File, string Credit, string SourceUrl);

    /// <summary>
    /// Örnek ilanların fotoğrafları (serbest lisanslı, Wikimedia Commons). Lisans gereği fotoğrafçı ve lisans
    /// ilan detayında görselin altında gösterilir. Ayrıntı: Persistence/SampleImages/KAYNAKLAR.md
    /// </summary>
    private static readonly Dictionary<string, SampleImage[]> SampleImages = new()
    {
        ["Örgü bebek patiği"] =
        [
            new("patik-1.jpg", "Aine D · CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:Pink_booties_-_Flickr_-_Aine_D.jpg"),
            new("patik-2.jpg", "normanack · CC BY 2.0", "https://commons.wikimedia.org/wiki/File:Knit_baby_booties_-_Flickr_-_normanack.jpg"),
            new("patik-3.jpg", "Natalia Wilson · CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:EZ_baby_bootees.jpg"),
        ],
        ["El yapımı sabun paketleme"] =
        [
            new("sabun-1.jpg", "Malene Thyssen · CC BY 2.5", "https://commons.wikimedia.org/wiki/File:Handmade_soap.jpg"),
            new("sabun-2.jpg", "Oystercard · CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Aleppo_soap_for_sale_in_Mardin,_Turkey.jpg"),
        ],
        ["Nikah şekeri hazırlama"] =
        [
            new("seker-1.jpg", "Itzuvit · CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Drag%C3%A9e_2011.jpg"),
            new("seker-2.jpg", "Missgmatthews · CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Rustic_Wedding_Favour.jpg"),
            new("seker-3.jpg", "Missgmatthews · CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Wedding_Favour.jpg"),
        ],
    };

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.Users.AnyAsync(ct)) await SeedUsersAndListingsAsync(ct);
        await SeedSampleImagesAsync(ct);
    }

    /// <summary>Fotoğrafı olmayan örnek ilanlara fotoğraflarını ekler (önceden kurulmuş veritabanlarında da çalışır).</summary>
    private async Task SeedSampleImagesAsync(CancellationToken ct)
    {
        var titles = SampleImages.Keys.ToList();
        var listings = await db.Listings.Where(l => titles.Contains(l.Title)).ToListAsync(ct);
        var assembly = typeof(DbSeeder).Assembly;
        var added = 0;

        foreach (var listing in listings.Where(l => l.ImageIds.Count == 0 && l.Status == ListingStatus.Published))
        {
            var ids = new List<Guid>();
            foreach (var image in SampleImages[listing.Title])
            {
                await using var resource = assembly.GetManifestResourceStream($"SampleImages.{image.File}");
                if (resource is null) { logger.LogWarning("Örnek görsel bulunamadı: {File}", image.File); continue; }

                var file = StoredFile.Create(listing.FirmId, "image/jpeg", resource.Length, clock.UtcNow);
                file.SetCredit(image.Credit, image.SourceUrl);
                file.Attach(clock.UtcNow);
                await storage.SaveAsync(file.Id, resource, ct);
                db.StoredFiles.Add(file);
                ids.Add(file.Id);
            }
            listing.ReplaceImages(ids);
            added += ids.Count;
        }

        if (added == 0) return;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Örnek ilanlara {Count} fotoğraf eklendi", added);
    }

    private async Task SeedUsersAndListingsAsync(CancellationToken ct)
    {

        var admin = User.CreateAdmin("5000000000", "Platform Yöneticisi");
        admin.SetPasswordHash(hasher.Hash("Admin123!"));

        var firm = User.RegisterFirm("5000000001", "Mehmet Demir", "Demir Tekstil Atölyesi", "1234567890", "İstanbul");
        firm.ApproveFirm();
        firm.SetPasswordHash(hasher.Hash("Firma123!"));

        var pendingFirm = User.RegisterFirm("5000000003", "Zeynep Yıldız", "Yıldız Ambalaj", "9876543210", "Bursa");
        pendingFirm.SetPasswordHash(hasher.Hash("Firma123!"));

        var worker1 = User.RegisterWorker("5000000002", "Ayşe Kaya", protector.Hash("10000000146"),
            new DateOnly(1985, 4, 12), "İstanbul", protector.Protect("TR000000000000000000000001"), clock.Today);
        worker1.SetPasswordHash(hasher.Hash("Isci1234!"));

        var worker2 = User.RegisterWorker("5000000004", "Fatma Şahin", protector.Hash("20000000046"),
            new DateOnly(1979, 9, 3), "Gaziantep", protector.Protect("TR000000000000000000000002"), clock.Today);
        worker2.SetPasswordHash(hasher.Hash("Isci1234!"));

        db.Users.AddRange(admin, firm, pendingFirm, worker1, worker2);

        var today = clock.Today;
        var listings = new[]
        {
            Listing.Create(firm.Id, "Örgü bebek patiği", "Akrilik bebek ipliği ile 0-6 ay bebek patiği. İplik ve tarif firma tarafından gönderilir.",
                "Örgü", "İstanbul", null, [], 1000, 18m, 50, 200, today.AddDays(30),
                "Onaylanan demo ile aynı ölçü ve renk. İlmek atlaması olmamalı, kusur oranı en fazla %3.",
                ShippingPayer.Firm, 5, today),
            Listing.Create(firm.Id, "El yapımı sabun paketleme", "Hazır sabunların kraft kağıda sarılması, etiket yapıştırılması ve rafya bağlanması.",
                "Paketleme", null, null, [], 5000, 1.5m, 500, 2000, today.AddDays(20),
                "Etiket ortalı ve düz olmalı, kağıtta yırtık olmamalı.",
                ShippingPayer.Firm, 3, today),
            Listing.Create(firm.Id, "Nikah şekeri hazırlama", "Tül keselere 5'er badem şekeri konması, kurdele ve isim kartı bağlanması.",
                "Organizasyon", "İstanbul", null, [], 800, 4m, 100, 400, today.AddDays(14),
                "Her kesede 5 şeker, kurdele fiyonklu, kartlar düz.",
                ShippingPayer.Worker, 3, today)
        };
        foreach (var l in listings) l.Publish();
        db.Listings.AddRange(listings);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Demo verisi yüklendi");
    }
}
