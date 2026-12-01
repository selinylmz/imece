using System.Security.Cryptography;
using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Common;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Imece.Application.Features.Auth;

// ============ 1. Adım: SMS kodu gönder ============

public sealed record SendPhoneCodeCommand(string PhoneNumber, VerificationPurpose Purpose) : IRequest<SendPhoneCodeResponse>;

/// <param name="DevCode">Yalnızca geliştirme ortamında dolu döner.</param>
public sealed record SendPhoneCodeResponse(Guid VerificationId, string MaskedPhone, DateTime ExpiresAt,
    int ResendAfterSeconds, string? DevCode);

public sealed class SendPhoneCodeValidator : AbstractValidator<SendPhoneCodeCommand>
{
    public SendPhoneCodeValidator()
    {
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Purpose).IsInEnum();
    }
}

public sealed class SendPhoneCodeHandler(IAppDbContext db, ISmsSender sms, ISensitiveDataProtector protector,
    IClock clock, IOptions<AuthOptions> options) : IRequestHandler<SendPhoneCodeCommand, SendPhoneCodeResponse>
{
    public async Task<SendPhoneCodeResponse> Handle(SendPhoneCodeCommand cmd, CancellationToken ct)
    {
        var o = options.Value;
        var phone = PhoneNumber.Normalize(cmd.PhoneNumber)!;
        var now = clock.UtcNow;

        // SMS ücretlidir ve kötüye kullanılabilir (SMS bombing): numara başına sıklık ve saatlik sınır.
        var recent = await db.PhoneVerifications
            .Where(v => v.PhoneNumber == phone && v.CreatedAt > now.AddHours(-1))
            .OrderByDescending(v => v.CreatedAt)
            .Select(v => v.CreatedAt)
            .ToListAsync(ct);

        if (recent.Count >= o.OtpMaxPerHour)
            throw new TooManyRequestsException("Bu numaraya çok fazla kod gönderildi. Lütfen bir saat sonra tekrar deneyin.", "verification.hourly_limit");
        if (recent.Count > 0 && (now - recent[0]).TotalSeconds < o.OtpResendSeconds)
        {
            var wait = o.OtpResendSeconds - (int)(now - recent[0]).TotalSeconds;
            throw new TooManyRequestsException($"Yeni kod istemek için {wait} saniye bekleyin.", "verification.resend_wait",
                new { seconds = wait });
        }

        var userExists = await db.Users.AnyAsync(u => u.PhoneNumber == phone, ct);
        if (cmd.Purpose == VerificationPurpose.Registration && userExists)
            throw new ConflictException("Bu numara ile kayıtlı bir hesap var. Giriş yapın veya şifrenizi sıfırlayın.", "auth.phone_registered");

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var verification = PhoneVerification.Issue(phone, cmd.Purpose, code, HashCode, now,
            TimeSpan.FromMinutes(o.OtpLifetimeMinutes));
        db.PhoneVerifications.Add(verification);
        await db.SaveChangesAsync(ct);

        // Şifre sıfırlamada numara kayıtlı değilse SMS gönderilmez ama yanıt aynıdır:
        // böylece kötü niyetli biri "bu numara sistemde var mı?" sorusunu cevaplayamaz.
        if (cmd.Purpose != VerificationPurpose.PasswordReset || userExists)
            await sms.SendToPhoneAsync(phone, $"imece doğrulama kodunuz: {code}. Bu kodu kimseyle paylaşmayın.", ct);

        return new SendPhoneCodeResponse(verification.Id, PhoneNumber.Mask(phone), verification.ExpiresAt,
            o.OtpResendSeconds, o.ExposeOtpInResponse ? code : null);
    }

    private string HashCode(Guid id, string code) => protector.Hash($"{id}:{code}");
}

// ============ 2. Adım: kodu doğrula ============

public sealed record VerifyPhoneCodeCommand(Guid VerificationId, string Code) : IRequest;

public sealed class VerifyPhoneCodeValidator : AbstractValidator<VerifyPhoneCodeCommand>
{
    public VerifyPhoneCodeValidator() =>
        RuleFor(x => x.Code).Matches(@"^\d{6}$").WithMessage("Kod 6 haneli olmalı.").WithErrorCode("validation.code_format");
}

public sealed class VerifyPhoneCodeHandler(IAppDbContext db, ISensitiveDataProtector protector, IClock clock,
    IOptions<AuthOptions> options) : IRequestHandler<VerifyPhoneCodeCommand>
{
    public async Task Handle(VerifyPhoneCodeCommand cmd, CancellationToken ct)
    {
        var verification = await db.PhoneVerifications.FindAsync([cmd.VerificationId], ct)
                           ?? throw new NotFoundException("Doğrulama", cmd.VerificationId);
        try
        {
            verification.Verify(protector.Hash($"{verification.Id}:{cmd.Code}"), clock.UtcNow, options.Value.OtpMaxAttempts);
        }
        finally
        {
            // Hatalı denemede de kaydediyoruz; aksi halde deneme sayacı artmaz ve kod sonsuz denenebilir.
            await db.SaveChangesAsync(ct);
        }
    }
}
