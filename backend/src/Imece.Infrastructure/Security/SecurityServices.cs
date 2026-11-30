using System.Security.Cryptography;
using System.Text;
using Imece.Application.Abstractions;
using Imece.Domain.Users;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Imece.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    /// <summary>HS256 anahtarı. Java sözleşme servisi de aynı anahtarla token doğrular.</summary>
    public string Secret { get; set; } = default!;
    public string Issuer { get; set; } = "imece";
    public string Audience { get; set; } = "imece";
    /// <summary>Access token kısa ömürlüdür; çalınsa bile en fazla bu kadar işe yarar. Oturum refresh token ile uzar.</summary>
    public int ExpiryMinutes { get; set; } = 15;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Secret));
}

internal sealed class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    public AccessToken CreateAccessToken(User user)
    {
        var o = options.Value;
        var expires = DateTime.UtcNow.AddMinutes(o.ExpiryMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(o.SigningKey, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                ["role"] = user.Role.ToString(),
                ["name"] = user.DisplayName
            }
        };
        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}

internal sealed class PasswordHasherAdapter : IPasswordHasher
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Subject = new();

    public string Hash(string password) => Hasher.HashPassword(Subject, password);

    public bool Verify(string hash, string password) =>
        Hasher.VerifyHashedPassword(Subject, hash, password) != PasswordVerificationResult.Failed;
}

public sealed class SecurityOptions
{
    public const string Section = "Security";
    /// <summary>TC kimlik hash'i için gizli "pepper". Üretimde secret store'dan gelir.</summary>
    public string HashPepper { get; set; } = default!;
}

/// <summary>KVKK: IBAN gibi alanlar Data Protection ile şifrelenir, TC kimlik HMAC ile tek yönlü hash'lenir.</summary>
internal sealed class SensitiveDataProtector(IDataProtectionProvider provider, IOptions<SecurityOptions> options)
    : ISensitiveDataProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("Imece.SensitiveData.v1");

    public string Protect(string plain) => _protector.Protect(plain);

    public string Unprotect(string cipher) => _protector.Unprotect(cipher);

    public string Hash(string plain)
    {
        var key = Encoding.UTF8.GetBytes(options.Value.HashPepper);
        return Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(plain)));
    }
}
