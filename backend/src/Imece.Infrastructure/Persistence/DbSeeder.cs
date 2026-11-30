using Imece.Application.Abstractions;
using Imece.Domain.Listings;
using Imece.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Imece.Infrastructure.Persistence;

/// <summary>Geliştirme / demo verisi. Yalnızca Development ortamında ve boş veritabanında çalışır.</summary>
public sealed class DbSeeder(AppDbContext db, IPasswordHasher hasher, ISensitiveDataProtector protector, IClock clock,
    ILogger<DbSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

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
                "Örgü", "İstanbul", null, null, 1000, 18m, 50, 200, today.AddDays(30),
                "Onaylanan demo ile aynı ölçü ve renk. İlmek atlaması olmamalı, kusur oranı en fazla %3.",
                ShippingPayer.Firm, 5, today),
            Listing.Create(firm.Id, "El yapımı sabun paketleme", "Hazır sabunların kraft kağıda sarılması, etiket yapıştırılması ve rafya bağlanması.",
                "Paketleme", null, null, null, 5000, 1.5m, 500, 2000, today.AddDays(20),
                "Etiket ortalı ve düz olmalı, kağıtta yırtık olmamalı.",
                ShippingPayer.Firm, 3, today),
            Listing.Create(firm.Id, "Nikah şekeri hazırlama", "Tül keselere 5'er badem şekeri konması, kurdele ve isim kartı bağlanması.",
                "Organizasyon", "İstanbul", null, null, 800, 4m, 100, 400, today.AddDays(14),
                "Her kesede 5 şeker, kurdele fiyonklu, kartlar düz.",
                ShippingPayer.Worker, 3, today)
        };
        foreach (var l in listings) l.Publish();
        db.Listings.AddRange(listings);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Demo verisi yüklendi");
    }
}
