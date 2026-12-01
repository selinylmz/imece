using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Imece.Application.Features.Auth;

// ============ Giriş ============

public sealed record LoginCommand(string PhoneNumber, string Password) : IRequest<AuthResult>;

public sealed class LoginHandler(IAppDbContext db, IPasswordHasher hasher, IClock clock, SessionIssuer sessions,
    IOptions<AuthOptions> options, ILogger<LoginHandler> logger) : IRequestHandler<LoginCommand, AuthResult>
{
    private const string InvalidCredentials = "Telefon numarası veya şifre hatalı.";

    public async Task<AuthResult> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var o = options.Value;
        var now = clock.UtcNow;
        var phone = PhoneNumber.Normalize(cmd.PhoneNumber);
        var user = phone is null ? null : await db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);

        if (user is null)
        {
            // Kullanıcı yokken de şifre hash'i hesaplanır: yanıt süresi "numara kayıtlı mı?" bilgisini sızdırmaz.
            hasher.Hash(cmd.Password);
            throw new UnauthorizedException(InvalidCredentials, "auth.invalid_credentials");
        }

        if (user.IsLockedOut(now))
            throw LockedError(user, now);

        if (!hasher.Verify(user.PasswordHash, cmd.Password))
        {
            user.RecordFailedLogin(now, o.MaxFailedLogins, TimeSpan.FromMinutes(o.LockoutMinutes));
            await db.SaveChangesAsync(ct);
            logger.LogWarning("Hatalı giriş denemesi: {Phone}", PhoneNumber.Mask(user.PhoneNumber));

            if (user.IsLockedOut(now)) throw LockedError(user, now);
            throw new UnauthorizedException(InvalidCredentials, "auth.invalid_credentials");
        }

        user.RecordSuccessfulLogin(now);
        var session = sessions.Issue(user);
        await db.SaveChangesAsync(ct);
        return session;
    }

    private static AccountLockedException LockedError(User user, DateTime now)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEndsAt!.Value - now).TotalMinutes));
        return new AccountLockedException(
            $"Çok fazla hatalı deneme yapıldı. Hesabınız {minutes} dakika kilitli. Şifrenizi unuttuysanız sıfırlayabilirsiniz.",
            "auth.locked", new { minutes });
    }
}

// ============ Token yenileme (sessiz oturum uzatma) ============

public sealed record RefreshSessionCommand(string? RefreshToken) : IRequest<AuthResult>;

public sealed class RefreshSessionHandler(IAppDbContext db, IClock clock, SessionIssuer sessions,
    ILogger<RefreshSessionHandler> logger) : IRequestHandler<RefreshSessionCommand, AuthResult>
{
    /// <summary>İki sekme aynı anda yenilerse ikincisi az önce değiştirilmiş token'ı gönderir; bu bir saldırı değildir.</summary>
    private static readonly TimeSpan RotationGrace = TimeSpan.FromSeconds(10);

    public async Task<AuthResult> Handle(RefreshSessionCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(cmd.RefreshToken)) throw new UnauthorizedException("Oturum bulunamadı.", "session.not_found");

        var now = clock.UtcNow;
        var hash = SessionIssuer.Hash(cmd.RefreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
                    ?? throw new UnauthorizedException("Oturum bulunamadı.", "session.not_found");

        if (token.RevokedAt is not null)
        {
            var benignRace = token.RevokedReason == "rotated" && now - token.RevokedAt.Value < RotationGrace;
            if (!benignRace)
            {
                // İptal edilmiş bir token tekrar kullanıldı: token çalınmış olabilir. Oturum ailesinin tamamı kapatılır.
                var family = await db.RefreshTokens
                    .Where(t => t.FamilyId == token.FamilyId && t.RevokedAt == null).ToListAsync(ct);
                family.ForEach(t => t.Revoke(now, "reuse-detected"));
                await db.SaveChangesAsync(ct);
                logger.LogWarning("Refresh token yeniden kullanıldı; oturum ailesi {Family} kapatıldı", token.FamilyId);
            }
            throw new UnauthorizedException("Oturumunuz sonlandı. Lütfen tekrar giriş yapın.", "session.revoked");
        }

        if (!token.IsActive(now)) throw new UnauthorizedException("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.", "session.expired");

        var user = await db.Users.FindAsync([token.UserId], ct) ?? throw new UnauthorizedException("Oturum bulunamadı.", "session.not_found");
        if (user.IsLockedOut(now)) throw new UnauthorizedException("Hesabınız geçici olarak kilitli.", "auth.locked_short");

        var session = sessions.Issue(user, token.FamilyId, out var next);
        token.Revoke(now, "rotated", next.Id);
        await db.SaveChangesAsync(ct);
        return session;
    }
}

// ============ Çıkış ============

public sealed record LogoutCommand(string? RefreshToken) : IRequest;

public sealed class LogoutHandler(IAppDbContext db, IClock clock) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(cmd.RefreshToken)) return;
        var hash = SessionIssuer.Hash(cmd.RefreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null) return;

        token.Revoke(clock.UtcNow, "logout");
        await db.SaveChangesAsync(ct);
    }
}

// ============ Oturumdaki kullanıcı ============

public sealed record GetMeQuery : IRequest<UserDto>;

public sealed class GetMeHandler(IAppDbContext db, ICurrentUser current) : IRequestHandler<GetMeQuery, UserDto>
{
    public async Task<UserDto> Handle(GetMeQuery q, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([current.UserId], ct) ?? throw new NotFoundException("Kullanıcı", current.UserId);
        return UserDto.From(user);
    }
}
