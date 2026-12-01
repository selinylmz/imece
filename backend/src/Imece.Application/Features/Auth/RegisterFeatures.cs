using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Application.Features.Growth;
using Imece.Domain.Users;
using Microsoft.Extensions.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Auth;

// 3. Adım: telefon doğrulandıktan sonra hesap bilgileri ve onaylarla kayıt.

public sealed record RegisterWorkerCommand(
    Guid VerificationId, string PhoneNumber, string Password, string FullName, string NationalId,
    DateOnly BirthDate, string? City, string Iban, bool AcceptTerms, bool AcceptKvkk) : IRequest<AuthResult>;

public sealed record RegisterFirmCommand(
    Guid VerificationId, string PhoneNumber, string Password, string FullName, string CompanyName,
    string TaxNumber, string? City, bool AcceptTerms, bool AcceptKvkk) : IRequest<AuthResult>;

public sealed class RegisterWorkerValidator : AbstractValidator<RegisterWorkerCommand>
{
    public RegisterWorkerValidator()
    {
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Ad soyad boş olamaz.").MaximumLength(120);
        RuleFor(x => x.NationalId).Must(TurkishNationalId.IsValid).WithMessage("Geçersiz T.C. kimlik numarası.");
        RuleFor(x => x.Iban).Must(i => System.Text.RegularExpressions.Regex.IsMatch(
                (i ?? "").Replace(" ", "").ToUpperInvariant(), @"^TR\d{24}$"))
            .WithMessage("IBAN TR ile başlamalı ve 26 karakter olmalı.");
        RuleFor(x => x.AcceptTerms).Equal(true).WithMessage("Kullanım sözleşmesini onaylamanız gerekiyor.");
        RuleFor(x => x.AcceptKvkk).Equal(true).WithMessage("KVKK aydınlatma metnini onaylamanız gerekiyor.");
    }
}

public sealed class RegisterFirmValidator : AbstractValidator<RegisterFirmCommand>
{
    public RegisterFirmValidator()
    {
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Yetkili adı boş olamaz.").MaximumLength(120);
        RuleFor(x => x.CompanyName).NotEmpty().WithMessage("Firma unvanı boş olamaz.").MaximumLength(200);
        RuleFor(x => x.TaxNumber).Matches(@"^\d{10}$").WithMessage("Vergi numarası 10 haneli olmalı.");
        RuleFor(x => x.AcceptTerms).Equal(true).WithMessage("Kullanım sözleşmesini onaylamanız gerekiyor.");
        RuleFor(x => x.AcceptKvkk).Equal(true).WithMessage("KVKK aydınlatma metnini onaylamanız gerekiyor.");
    }
}

public sealed class RegisterHandlers(
    IAppDbContext db, IPasswordHasher hasher, ISensitiveDataProtector protector, IClock clock,
    IRequestInfo request, SessionIssuer sessions, IOptions<LaunchOptions> launch) :
    IRequestHandler<RegisterWorkerCommand, AuthResult>,
    IRequestHandler<RegisterFirmCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterWorkerCommand cmd, CancellationToken ct)
    {
        PreLaunchGuard.EnsureOpen(launch, "üyelik");
        var phone = await ConsumeVerification(cmd.VerificationId, cmd.PhoneNumber, ct);

        var nationalIdHash = protector.Hash(cmd.NationalId);
        if (await db.Users.AnyAsync(u => u.NationalIdHash == nationalIdHash, ct))
            throw new ConflictException("Bu T.C. kimlik numarası ile kayıtlı bir hesap var.");

        // Üretimde burada NVİ KPS servisiyle ad-soyad ve doğum yılı eşleşmesi doğrulanır.
        var user = User.RegisterWorker(phone, cmd.FullName.Trim(), nationalIdHash, cmd.BirthDate, cmd.City,
            protector.Protect(cmd.Iban.Replace(" ", "").ToUpperInvariant()), clock.Today);

        return await Complete(user, cmd.Password, ct);
    }

    public async Task<AuthResult> Handle(RegisterFirmCommand cmd, CancellationToken ct)
    {
        PreLaunchGuard.EnsureOpen(launch, "üyelik");
        var phone = await ConsumeVerification(cmd.VerificationId, cmd.PhoneNumber, ct);
        var user = User.RegisterFirm(phone, cmd.FullName.Trim(), cmd.CompanyName.Trim(), cmd.TaxNumber, cmd.City);
        return await Complete(user, cmd.Password, ct);
    }

    /// <summary>Telefonun gerçekten bu kişiye ait olduğu SMS koduyla kanıtlanmış olmalı.</summary>
    private async Task<string> ConsumeVerification(Guid verificationId, string rawPhone, CancellationToken ct)
    {
        var phone = PhoneNumber.Normalize(rawPhone)!;
        var verification = await db.PhoneVerifications.FindAsync([verificationId], ct)
                           ?? throw new ConflictException("Telefon doğrulaması bulunamadı. Lütfen yeniden kod isteyin.");
        verification.Consume(phone, VerificationPurpose.Registration, clock.UtcNow);

        if (await db.Users.AnyAsync(u => u.PhoneNumber == phone, ct))
            throw new ConflictException("Bu numara ile kayıtlı bir hesap var.");
        return phone;
    }

    private async Task<AuthResult> Complete(User user, string password, CancellationToken ct)
    {
        var now = clock.UtcNow;
        user.SetPasswordHash(hasher.Hash(password));
        user.RecordSuccessfulLogin(now);
        db.Users.Add(user);

        db.UserConsents.Add(UserConsent.Record(user.Id, ConsentType.TermsOfUse, ConsentVersions.TermsOfUse, now, request.IpAddress));
        db.UserConsents.Add(UserConsent.Record(user.Id, ConsentType.Kvkk, ConsentVersions.Kvkk, now, request.IpAddress));

        var session = sessions.Issue(user);
        await db.SaveChangesAsync(ct); // kullanıcı, onaylar, refresh token ve doğrulama tek transaction'da
        return session;
    }
}
