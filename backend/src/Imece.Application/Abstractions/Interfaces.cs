using Imece.Domain.Assignments;
using Imece.Domain.Listings;
using Imece.Domain.Payments;
using Imece.Domain.Ratings;
using Imece.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Listing> Listings { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Rating> Ratings { get; }
    DbSet<PhoneVerification> PhoneVerifications { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<UserConsent> UserConsents { get; }
    DbSet<Domain.Growth.WaitlistEntry> WaitlistEntries { get; }
    DbSet<Domain.Growth.FirmLead> FirmLeads { get; }
    DbSet<Domain.Growth.LandingVisit> LandingVisits { get; }
    DbSet<Domain.Files.StoredFile> StoredFiles { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>İsteğin geldiği IP ve cihaz bilgisi (kanıt kayıtları ve oturum takibi için).</summary>
public interface IRequestInfo
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    UserRole Role { get; }
}

public interface IClock
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    /// <summary>Kısa ömürlü JWT. Hem .NET API hem Java sözleşme servisi bunu doğrular.</summary>
    AccessToken CreateAccessToken(User user);
}

public interface ISensitiveDataProtector
{
    string Protect(string plain);
    string Unprotect(string cipher);
    /// <summary>Tek yönlü, tuzlanmış hash. Benzersizlik kontrolü için (örn. TC kimlik).</summary>
    string Hash(string plain);
}

/// <summary>Lisanslı ödeme kuruluşunun (iyzico, PayTR vb.) pazaryeri / escrow API'si için port.</summary>
public interface IPaymentGateway
{
    Task<string> HoldAsync(Guid assignmentId, decimal amount, CancellationToken ct);
    Task ReleaseAsync(string providerReference, decimal toWorker, decimal commission, decimal refundToFirm, CancellationToken ct);
}

public interface ISmsSender
{
    /// <summary>Mesajlar gerçekten telefona gidiyor mu? (Sadece loglayan geliştirme adaptörü için false.)</summary>
    bool DeliversToPhones { get; }

    /// <summary>Kayıtlı kullanıcıya bildirim.</summary>
    Task SendAsync(Guid userId, string message, CancellationToken ct);

    /// <summary>Henüz kullanıcı olmayan bir numaraya (doğrulama kodu).</summary>
    Task SendToPhoneAsync(string phoneNumber, string message, CancellationToken ct);
}

/// <summary>
/// Yüklenen dosyaların (ilan görselleri) depolandığı yer için port. Geliştirmede ve tek sunucuda yerel disk;
/// büyüyünce S3 uyumlu bir nesne depolamaya (MinIO, Cloudflare R2, AWS S3) geçmek için yalnızca adaptör değişir.
/// Dosyalar yalnızca kimlikle (Guid) adreslenir; kullanıcının verdiği dosya adı hiç kullanılmaz (yol enjeksiyonu olmaz).
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(Guid id, Stream content, CancellationToken ct);
    Task<Stream?> OpenReadAsync(Guid id, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

/// <summary>
/// Entegrasyon olaylarını outbox tablosuna yazar. Aynı DbContext / transaction içinde
/// kaydedildiği için olay ancak iş verisi başarıyla commit edilirse yayınlanır.
/// </summary>
public interface IIntegrationEventOutbox
{
    void Enqueue(string eventType, object payload);
}
