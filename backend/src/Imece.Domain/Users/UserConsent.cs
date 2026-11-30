using Imece.Domain.Common;

namespace Imece.Domain.Users;

public enum ConsentType
{
    Kvkk = 1,
    TermsOfUse = 2
}

/// <summary>Yayındaki metin sürümleri. Metin değişince sürüm artırılır ve kullanıcıdan yeniden onay istenir.</summary>
public static class ConsentVersions
{
    public const string Kvkk = "KVKK-2026-11";
    public const string TermsOfUse = "KULLANIM-2026-11";
}

/// <summary>
/// KVKK aydınlatma metni ve kullanım sözleşmesi onayının kanıtı: kim, hangi sürümü, ne zaman, hangi IP'den onayladı.
/// Bir uyuşmazlıkta "kullanıcı bunu onaylamıştı" diyebilmek için ekrandaki kutucuk yetmez, kayıt gerekir.
/// </summary>
public sealed class UserConsent : Entity
{
    public Guid UserId { get; private set; }
    public ConsentType Type { get; private set; }
    public string Version { get; private set; } = default!;
    public DateTime AcceptedAt { get; private set; }
    public string? IpAddress { get; private set; }

    private UserConsent() { }

    public static UserConsent Record(Guid userId, ConsentType type, string version, DateTime now, string? ip) =>
        new() { UserId = userId, Type = type, Version = version, AcceptedAt = now, IpAddress = ip };
}
