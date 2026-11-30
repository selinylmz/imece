using Imece.Domain.Common;

namespace Imece.Domain.Users;

/// <summary>
/// Uzun ömürlü oturum anahtarı. Kısa ömürlü (15 dk) access token'ın süresi dolunca yenisini almak için kullanılır.
///
/// Güvenlik kuralları:
/// - Token'ın kendisi değil, SHA-256 özeti saklanır.
/// - Her kullanımda yenisiyle değiştirilir (rotation). Eski token iptal edilir.
/// - Aynı oturumdan türeyen token'lar bir "aile" (FamilyId) oluşturur. İptal edilmiş bir token tekrar
///   kullanılırsa token çalınmış demektir ve bütün aile iptal edilir (reuse detection).
/// </summary>
public sealed class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = default!;
    public Guid FamilyId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string? CreatedByIp { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    private RefreshToken() { }

    public static RefreshToken Issue(Guid userId, string tokenHash, Guid familyId, DateTime now, TimeSpan lifetime, string? ip) =>
        new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime),
            CreatedByIp = ip
        };

    public bool IsActive(DateTime now) => RevokedAt is null && now < ExpiresAt;

    public void Revoke(DateTime now, string reason, Guid? replacedBy = null)
    {
        if (RevokedAt is not null) return;
        RevokedAt = now;
        RevokedReason = reason;
        ReplacedByTokenId = replacedBy;
    }
}
