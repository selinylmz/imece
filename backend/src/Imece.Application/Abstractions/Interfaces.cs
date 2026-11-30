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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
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

public interface ITokenService
{
    string CreateToken(User user);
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
    Task SendAsync(Guid userId, string message, CancellationToken ct);
}

/// <summary>
/// Entegrasyon olaylarını outbox tablosuna yazar. Aynı DbContext / transaction içinde
/// kaydedildiği için olay ancak iş verisi başarıyla commit edilirse yayınlanır.
/// </summary>
public interface IIntegrationEventOutbox
{
    void Enqueue(string eventType, object payload);
}
