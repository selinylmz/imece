using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Domain.Users;
using Microsoft.Extensions.Options;

namespace Imece.Application.Features.Auth;

/// <summary>appsettings.json → "Auth" bölümü. Güvenlik sınırları koddan değil yapılandırmadan gelir.</summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";

    public int RefreshTokenDays { get; set; } = 14;
    public int MaxFailedLogins { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;

    public int OtpLifetimeMinutes { get; set; } = 3;
    public int OtpMaxAttempts { get; set; } = 5;
    public int OtpResendSeconds { get; set; } = 60;
    public int OtpMaxPerHour { get; set; } = 5;

    /// <summary>Yalnızca geliştirme: SMS sağlayıcısı olmadığı için kod API yanıtında döner.</summary>
    public bool ExposeOtpInResponse { get; set; }
}

public sealed record UserDto(Guid Id, string Role, string FullName, string DisplayName, string PhoneNumber, string? City, bool IsApproved)
{
    public static UserDto From(User u) =>
        new(u.Id, u.Role.ToString(), u.FullName, u.DisplayName, u.PhoneNumber, u.City, u.IsApproved);
}

/// <summary>Tarayıcıya JSON olarak dönen kısım. Refresh token burada YOK; o httpOnly çerezle gider.</summary>
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

/// <summary>Handler'ın controller'a verdiği tam sonuç: controller refresh token'ı çereze yazar.</summary>
public sealed record AuthResult(AuthResponse Response, string RefreshToken, DateTime RefreshExpiresAt);

/// <summary>
/// Giriş, kayıt ve token yenileme sonrasında oturum açar: bir access token (JWT) ve bir refresh token üretir.
/// Refresh token'ın sadece SHA-256 özeti veritabanına yazılır.
/// </summary>
public sealed class SessionIssuer(IAppDbContext db, ITokenService tokens, IClock clock, IRequestInfo request,
    IOptions<AuthOptions> options)
{
    public AuthResult Issue(User user, Guid? familyId = null) => Issue(user, familyId, out _);

    public AuthResult Issue(User user, Guid? familyId, out RefreshToken refreshToken)
    {
        var access = tokens.CreateAccessToken(user);
        var raw = GenerateToken();

        refreshToken = RefreshToken.Issue(user.Id, Hash(raw), familyId ?? Guid.NewGuid(), clock.UtcNow,
            TimeSpan.FromDays(options.Value.RefreshTokenDays), request.IpAddress);
        db.RefreshTokens.Add(refreshToken);

        return new AuthResult(new AuthResponse(access.Token, access.ExpiresAt, UserDto.From(user)), raw, refreshToken.ExpiresAt);
    }

    public static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    /// <summary>384 bit kriptografik rastgele değer; tahmin edilemez.</summary>
    private static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

internal static class AuthValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidPhone<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(p => PhoneNumber.Normalize(p) is not null)
            .WithMessage("Geçerli bir cep telefonu numarası girin (örn. 0532 123 45 67).").WithErrorCode("validation.phone");

    /// <summary>En az 8 karakter, en az bir harf ve bir rakam.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Şifre boş olamaz.").WithErrorCode("validation.password_required")
            .MinimumLength(8).WithMessage("Şifre en az 8 karakter olmalı.").WithErrorCode("validation.password_min")
            .MaximumLength(128).WithMessage("Şifre en fazla 128 karakter olabilir.").WithErrorCode("validation.password_max")
            .Matches(@"\p{L}").WithMessage("Şifre en az bir harf içermeli.").WithErrorCode("validation.password_letter")
            .Matches(@"\d").WithMessage("Şifre en az bir rakam içermeli.").WithErrorCode("validation.password_digit");
}
