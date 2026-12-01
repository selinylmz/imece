using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Application.Features.Auth;
using Imece.Domain.Growth;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Imece.Application.Features.Growth;

/// <summary>appsettings → "Launch". Ön kayıt modunda gerçek kayıt ve başvuru kapalıdır; talep ölçülür.</summary>
public sealed class LaunchOptions
{
    public const string Section = "Launch";
    public bool PreLaunchMode { get; set; }

    public static readonly string[] Categories = ["Örgü", "Paketleme", "Organizasyon", "Tekstil", "Montaj", "El sanatı"];
}

/// <summary>Ön kayıt döneminde gerçek kayıt ve başvuru sunucu tarafında da kapalıdır (yalnızca butonu gizlemek yetmez).</summary>
public static class PreLaunchGuard
{
    public const string Registration = "registration";
    public const string Apply = "apply";

    public static void EnsureOpen(IOptions<LaunchOptions> options, string action)
    {
        if (!options.Value.PreLaunchMode) return;
        var what = action == Registration ? "üyelik" : "ilanlara başvuru";
        throw new ForbiddenException(
            $"Platform açılış hazırlığında; {what} henüz açık değil. Ön kayıt yaparak sıraya girebilirsiniz.",
            $"prelaunch.{action}_closed");
    }
}

/// <param name="SmsEnabled">
/// Kullanıcı SMS kodunu gerçekten alabiliyor mu? Gerçek SMS sağlayıcısı bağlıysa ya da geliştirme ortamında kod
/// ekranda gösteriliyorsa true. False ise ön yüz isteğe bağlı doğrulama adımlarını göstermez.
/// </param>
public sealed record PlatformConfigDto(bool PreLaunch, bool SmsEnabled, IReadOnlyList<string> Categories);

public sealed record GetPlatformConfigQuery : IRequest<PlatformConfigDto>;

public sealed class GetPlatformConfigHandler(IOptions<LaunchOptions> options, IOptions<AuthOptions> auth, ISmsSender sms)
    : IRequestHandler<GetPlatformConfigQuery, PlatformConfigDto>
{
    public Task<PlatformConfigDto> Handle(GetPlatformConfigQuery q, CancellationToken ct) =>
        Task.FromResult(new PlatformConfigDto(
            options.Value.PreLaunchMode,
            sms.DeliversToPhones || auth.Value.ExposeOtpInResponse,
            LaunchOptions.Categories));
}

// ============ Ziyaret kaydı (dönüşüm oranı için) ============

public sealed record RecordVisitCommand(string VisitorId, string Path, Attribution? Attribution) : IRequest;

public sealed class RecordVisitValidator : AbstractValidator<RecordVisitCommand>
{
    public RecordVisitValidator()
    {
        RuleFor(x => x.VisitorId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Path).NotEmpty().MaximumLength(200);
    }
}

public sealed class RecordVisitHandler(IAppDbContext db, IClock clock) : IRequestHandler<RecordVisitCommand>
{
    public async Task Handle(RecordVisitCommand cmd, CancellationToken ct)
    {
        var now = clock.UtcNow;
        // Aynı ziyaretçinin 30 dakika içindeki tekrar gelişleri tek ziyaret sayılır (oturum mantığı).
        var recent = await db.LandingVisits.AnyAsync(v => v.VisitorId == cmd.VisitorId && v.VisitedAt > now.AddMinutes(-30), ct);
        if (recent) return;

        db.LandingVisits.Add(LandingVisit.Record(cmd.VisitorId, cmd.Path, cmd.Attribution ?? Attribution.Direct, now));
        await db.SaveChangesAsync(ct);
    }
}

// ============ Üretici ön kaydı ============

public sealed record JoinWaitlistCommand(
    string FullName, string PhoneNumber, string City, IReadOnlyList<string> Categories, int WeeklyHours,
    Guid? InterestedListingId, bool AcceptKvkk, Attribution? Attribution) : IRequest<JoinWaitlistResponse>;

public sealed record JoinWaitlistResponse(Guid EntryId, bool AlreadyJoined, bool PhoneVerified);

public sealed class JoinWaitlistValidator : AbstractValidator<JoinWaitlistCommand>
{
    public JoinWaitlistValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Ad soyad boş olamaz.").WithErrorCode("validation.full_name_required").MaximumLength(120);
        RuleFor(x => x.PhoneNumber).Must(p => PhoneNumber.Normalize(p) is not null)
            .WithMessage("Geçerli bir cep telefonu numarası girin.").WithErrorCode("validation.phone");
        RuleFor(x => x.City).NotEmpty().WithMessage("Şehir seçin.").WithErrorCode("validation.city_required").MaximumLength(60);
        RuleFor(x => x.Categories).NotEmpty().WithMessage("En az bir iş türü seçin.").WithErrorCode("validation.category_required");
        RuleForEach(x => x.Categories).Must(c => LaunchOptions.Categories.Contains(c)).WithMessage("Geçersiz iş türü.").WithErrorCode("validation.category_invalid");
        RuleFor(x => x.WeeklyHours).InclusiveBetween(1, 80).WithMessage("Haftalık saat 1 ile 80 arasında olmalı.").WithErrorCode("validation.weekly_hours");
        RuleFor(x => x.AcceptKvkk).Equal(true).WithMessage("KVKK aydınlatma metnini onaylamanız gerekiyor.").WithErrorCode("validation.accept_kvkk");
    }
}

public sealed class JoinWaitlistHandler(IAppDbContext db, IClock clock, IRequestInfo request)
    : IRequestHandler<JoinWaitlistCommand, JoinWaitlistResponse>
{
    public async Task<JoinWaitlistResponse> Handle(JoinWaitlistCommand cmd, CancellationToken ct)
    {
        var phone = PhoneNumber.Normalize(cmd.PhoneNumber)!;
        var now = clock.UtcNow;

        var existing = await db.WaitlistEntries.FirstOrDefaultAsync(w => w.PhoneNumber == phone, ct);
        if (existing is not null)
        {
            existing.Update(cmd.FullName, cmd.City, cmd.Categories, cmd.WeeklyHours, cmd.InterestedListingId, now, request.IpAddress);
            await db.SaveChangesAsync(ct);
            return new JoinWaitlistResponse(existing.Id, AlreadyJoined: true, existing.PhoneVerifiedAt is not null);
        }

        var entry = WaitlistEntry.Join(cmd.FullName, phone, cmd.City, cmd.Categories, cmd.WeeklyHours,
            cmd.InterestedListingId, cmd.Attribution ?? Attribution.Direct, now, request.IpAddress);
        db.WaitlistEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return new JoinWaitlistResponse(entry.Id, AlreadyJoined: false, PhoneVerified: false);
    }
}

/// <summary>Ön kayıttan sonra (isteğe bağlı) SMS doğrulaması. Doğrulayan oranı, ilginin ciddiyetini gösterir.</summary>
public sealed record ConfirmWaitlistPhoneCommand(Guid EntryId, Guid VerificationId) : IRequest;

public sealed class ConfirmWaitlistPhoneHandler(IAppDbContext db, IClock clock) : IRequestHandler<ConfirmWaitlistPhoneCommand>
{
    public async Task Handle(ConfirmWaitlistPhoneCommand cmd, CancellationToken ct)
    {
        var entry = await db.WaitlistEntries.FindAsync([cmd.EntryId], ct) ?? throw new NotFoundException("Ön kayıt", cmd.EntryId);
        var verification = await db.PhoneVerifications.FindAsync([cmd.VerificationId], ct)
                           ?? throw new ConflictException("Doğrulama bulunamadı.", "verification.not_found");

        verification.Consume(entry.PhoneNumber, VerificationPurpose.Waitlist, clock.UtcNow);
        entry.MarkPhoneVerified(clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}

// ============ Firma talebi ============

public sealed record SubmitFirmLeadCommand(
    string CompanyName, string ContactName, string PhoneNumber, string City, string Category,
    string ProductDescription, int Quantity, decimal? TargetUnitPrice, DateOnly? NeededBy, string? Notes,
    bool AcceptKvkk, Attribution? Attribution) : IRequest<Guid>;

public sealed class SubmitFirmLeadValidator : AbstractValidator<SubmitFirmLeadCommand>
{
    public SubmitFirmLeadValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().WithMessage("Firma adı boş olamaz.").WithErrorCode("validation.company_name_required").MaximumLength(200);
        RuleFor(x => x.ContactName).NotEmpty().WithMessage("Yetkili adı boş olamaz.").WithErrorCode("validation.contact_name_required").MaximumLength(120);
        RuleFor(x => x.PhoneNumber).Must(p => PhoneNumber.Normalize(p) is not null)
            .WithMessage("Geçerli bir cep telefonu numarası girin.").WithErrorCode("validation.phone");
        RuleFor(x => x.City).NotEmpty().WithMessage("Şehir girin.").WithErrorCode("validation.city_required").MaximumLength(60);
        RuleFor(x => x.Category).Must(c => LaunchOptions.Categories.Contains(c)).WithMessage("İş türü seçin.").WithErrorCode("validation.category_required");
        RuleFor(x => x.ProductDescription).NotEmpty().WithMessage("Ürünü kısaca anlatın.").WithErrorCode("validation.description_required").MaximumLength(2000);
        RuleFor(x => x.Quantity).InclusiveBetween(1, 10_000_000).WithMessage("Adet geçerli değil.").WithErrorCode("validation.quantity");
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.AcceptKvkk).Equal(true).WithMessage("KVKK aydınlatma metnini onaylamanız gerekiyor.").WithErrorCode("validation.accept_kvkk");
    }
}

public sealed class SubmitFirmLeadHandler(IAppDbContext db, IRequestInfo request, ISmsSender sms)
    : IRequestHandler<SubmitFirmLeadCommand, Guid>
{
    public async Task<Guid> Handle(SubmitFirmLeadCommand cmd, CancellationToken ct)
    {
        var lead = FirmLead.Submit(cmd.CompanyName, cmd.ContactName, PhoneNumber.Normalize(cmd.PhoneNumber)!, cmd.City,
            cmd.Category, cmd.ProductDescription, cmd.Quantity, cmd.TargetUnitPrice, cmd.NeededBy, cmd.Notes,
            cmd.Attribution ?? Attribution.Direct, request.IpAddress);
        db.FirmLeads.Add(lead);
        await db.SaveChangesAsync(ct);

        await sms.SendToPhoneAsync(lead.PhoneNumber,
            "imece: Talebinizi aldık. En geç 1 iş günü içinde sizi arayacağız.", ct);
        return lead.Id;
    }
}
