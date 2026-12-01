using System.Security.Cryptography;
using System.Text;
using Imece.Domain.Common;

namespace Imece.Domain.Users;

public enum VerificationPurpose
{
    Registration = 1,
    PasswordReset = 2,
    Waitlist = 3
}

/// <summary>
/// SMS ile gönderilen tek kullanımlık doğrulama kodu (OTP).
/// Yaşam döngüsü: Issue (kod üretildi) → Verify (kullanıcı kodu girdi) → Consume (kayıt / şifre sıfırlama işlemi kullandı).
/// Kod veritabanında düz metin değil, hash olarak durur; veritabanı sızsa bile kodlar okunamaz.
/// </summary>
public sealed class PhoneVerification : Entity
{
    /// <summary>Kod doğrulandıktan sonra kayıt formunu doldurmak için tanınan süre.</summary>
    public static readonly TimeSpan UsableAfterVerification = TimeSpan.FromMinutes(15);

    public string PhoneNumber { get; private set; } = default!;
    public VerificationPurpose Purpose { get; private set; }
    public string CodeHash { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public DateTime? ConsumedAt { get; private set; }

    private PhoneVerification() { }

    /// <param name="hashCode">Kodun hash'ini üreten fonksiyon. Kaydın Id'si tuz (salt) olarak kullanılır.</param>
    public static PhoneVerification Issue(string phoneNumber, VerificationPurpose purpose, string code,
        Func<Guid, string, string> hashCode, DateTime now, TimeSpan lifetime)
    {
        var v = new PhoneVerification
        {
            PhoneNumber = phoneNumber,
            Purpose = purpose,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime)
        };
        v.CodeHash = hashCode(v.Id, code);
        return v;
    }

    /// <summary>
    /// Girilen kodu kontrol eder. Hatalı her deneme sayılır; sınıra ulaşınca kod kilitlenir.
    /// Çağıran taraf hata durumunda da kaydetmelidir, yoksa deneme sayacı kaybolur.
    /// </summary>
    public void Verify(string codeHash, DateTime now, int maxAttempts)
    {
        if (VerifiedAt is not null) return; // aynı kodu iki kez göndermek sorun değil

        Guard.Against(ConsumedAt is not null, "verification.used", "Bu kod zaten kullanıldı. Yeni kod isteyin.");
        Guard.Against(now > ExpiresAt, "verification.expired", "Kodun süresi doldu. Yeni kod isteyin.");
        Guard.Against(Attempts >= maxAttempts, "verification.locked", "Çok fazla hatalı deneme yapıldı. Yeni kod isteyin.");

        // Sabit zamanlı karşılaştırma: yanıt süresinden kodun kaç hanesinin doğru olduğu anlaşılamaz.
        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(codeHash), Encoding.ASCII.GetBytes(CodeHash));

        if (!matches)
        {
            Attempts++;
            var left = maxAttempts - Attempts;
            throw left > 0
                ? new DomainException("verification.invalid_code", $"Kod hatalı. {left} deneme hakkınız kaldı.", new { left })
                : new DomainException("verification.invalid_code_last", "Kod hatalı. Yeni kod isteyin.");
        }

        VerifiedAt = now;
    }

    /// <summary>Doğrulanmış kodu tek seferlik olarak harcar (kayıt veya şifre sıfırlama).</summary>
    public void Consume(string phoneNumber, VerificationPurpose purpose, DateTime now)
    {
        Guard.Against(PhoneNumber != phoneNumber || Purpose != purpose, "verification.mismatch",
            "Telefon doğrulaması bu işlem için geçerli değil.");
        Guard.Against(VerifiedAt is null, "verification.not_verified", "Önce telefon numaranızı doğrulayın.");
        Guard.Against(ConsumedAt is not null, "verification.used", "Bu doğrulama zaten kullanıldı.");
        Guard.Against(now > VerifiedAt!.Value.Add(UsableAfterVerification), "verification.expired",
            "Doğrulamanın süresi doldu. Lütfen numaranızı yeniden doğrulayın.");

        ConsumedAt = now;
    }
}
