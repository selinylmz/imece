using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Auth;

/// <summary>
/// Şifremi unuttum: önce SendPhoneCode (Purpose = PasswordReset) ve VerifyPhoneCode, sonra bu komut.
/// Şifre değişince kullanıcının tüm açık oturumları kapatılır (şifre çalındıysa saldırganın oturumu da düşer).
/// </summary>
public sealed record ResetPasswordCommand(Guid VerificationId, string PhoneNumber, string NewPassword) : IRequest;

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

public sealed class ResetPasswordHandler(IAppDbContext db, IPasswordHasher hasher, IClock clock, ISmsSender sms)
    : IRequestHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand cmd, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var phone = PhoneNumber.Normalize(cmd.PhoneNumber)!;

        var verification = await db.PhoneVerifications.FindAsync([cmd.VerificationId], ct)
                           ?? throw new ConflictException("Doğrulama bulunamadı. Lütfen yeniden kod isteyin.", "verification.not_found");
        verification.Consume(phone, VerificationPurpose.PasswordReset, now);

        var user = await db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct)
                   ?? throw new ConflictException("Doğrulama bulunamadı. Lütfen yeniden kod isteyin.", "verification.not_found");

        user.ChangePassword(hasher.Hash(cmd.NewPassword), now);

        var sessions = await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null).ToListAsync(ct);
        sessions.ForEach(t => t.Revoke(now, "password-reset"));

        await db.SaveChangesAsync(ct);
        await sms.SendAsync(user.Id, "imece şifreniz değiştirildi. Bu işlemi siz yapmadıysanız bizimle iletişime geçin.", ct);
    }
}
