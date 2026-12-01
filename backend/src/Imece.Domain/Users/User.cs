using Imece.Domain.Common;

namespace Imece.Domain.Users;

public enum UserRole
{
    Worker = 1,
    Firm = 2,
    Admin = 3
}

public sealed class User : AggregateRoot
{
    public const int MinimumAge = 18;

    public UserRole Role { get; private set; }
    public string PhoneNumber { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public string? City { get; private set; }

    // İşçi alanları (KVKK: TC kimlik düz metin tutulmaz, sadece hash; IBAN şifreli tutulur)
    public string? NationalIdHash { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public string? EncryptedIban { get; private set; }

    // Firma alanları
    public string? CompanyName { get; private set; }
    public string? TaxNumber { get; private set; }
    public bool IsApproved { get; private set; }

    // Oturum güvenliği
    public int FailedLoginCount { get; private set; }
    public DateTime? LockoutEndsAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime? PasswordChangedAt { get; private set; }

    private User() { }

    public static User RegisterWorker(
        string phoneNumber, string fullName, string nationalIdHash, DateOnly birthDate,
        string? city, string encryptedIban, DateOnly today)
    {
        Guard.Against(AgeOn(birthDate, today) < MinimumAge, "user.underage",
            $"Platforma yalnızca {MinimumAge} yaşından büyükler kayıt olabilir.", new { age = MinimumAge });

        return new User
        {
            Role = UserRole.Worker,
            PhoneNumber = phoneNumber,
            FullName = fullName,
            NationalIdHash = nationalIdHash,
            BirthDate = birthDate,
            City = city,
            EncryptedIban = encryptedIban,
            IsApproved = true
        };
    }

    public static User RegisterFirm(string phoneNumber, string fullName, string companyName, string taxNumber, string? city)
    {
        Guard.Against(taxNumber.Length != 10 || !taxNumber.All(char.IsDigit), "user.invalid_tax_number",
            "Vergi numarası 10 haneli olmalıdır.");

        return new User
        {
            Role = UserRole.Firm,
            PhoneNumber = phoneNumber,
            FullName = fullName,
            CompanyName = companyName,
            TaxNumber = taxNumber,
            City = city,
            IsApproved = false // firmalar yönetici onayından sonra ilan açabilir
        };
    }

    public static User CreateAdmin(string phoneNumber, string fullName) => new()
    {
        Role = UserRole.Admin,
        PhoneNumber = phoneNumber,
        FullName = fullName,
        IsApproved = true
    };

    public void SetPasswordHash(string hash) => PasswordHash = hash;

    // ---- Giriş denemeleri ve hesap kilitleme (kaba kuvvet saldırısına karşı) ----

    public bool IsLockedOut(DateTime now) => LockoutEndsAt is not null && LockoutEndsAt > now;

    /// <summary>Art arda belirli sayıda hatalı şifreden sonra hesap geçici olarak kilitlenir.</summary>
    public void RecordFailedLogin(DateTime now, int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockoutEndsAt = now.Add(lockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin(DateTime now)
    {
        FailedLoginCount = 0;
        LockoutEndsAt = null;
        LastLoginAt = now;
    }

    /// <summary>Şifre değişince kilit de kalkar; kullanıcı SMS ile kimliğini zaten kanıtlamıştır.</summary>
    public void ChangePassword(string hash, DateTime now)
    {
        PasswordHash = hash;
        PasswordChangedAt = now;
        FailedLoginCount = 0;
        LockoutEndsAt = null;
    }

    public void ApproveFirm()
    {
        Guard.Against(Role != UserRole.Firm, "user.not_firm", "Yalnızca firmalar onaylanabilir.");
        IsApproved = true;
    }

    public string DisplayName => Role == UserRole.Firm ? CompanyName ?? FullName : FullName;

    public static int AgeOn(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age)) age--;
        return age;
    }
}
