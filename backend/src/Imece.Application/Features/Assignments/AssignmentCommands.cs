using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Assignments;
using Imece.Domain.Payments;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Imece.Application.Features.Assignments;

public sealed class PaymentOptions
{
    public const string Section = "Payments";
    /// <summary>Firmadan alınan platform komisyonu (iş analizi, bölüm 9: %8-12 aralığında test edilecek).</summary>
    public decimal CommissionRate { get; set; } = 0.10m;
}

// ============ İşçi komutları ============

public sealed record ApplyToListingCommand(Guid ListingId, int Quantity, string? Note) : IRequest<Guid>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed class ApplyToListingValidator : AbstractValidator<ApplyToListingCommand>
{
    public ApplyToListingValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed record SubmitDemoCommand(Guid AssignmentId, string Reference) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed record ShipProductCommand(Guid AssignmentId, string TrackingCode) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed record WithdrawApplicationCommand(Guid AssignmentId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed record OpenDisputeCommand(Guid AssignmentId, string Reason) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed record AcceptRejectionCommand(Guid AssignmentId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

// ============ Firma komutları ============

public sealed record RequestDemoCommand(Guid AssignmentId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record ApproveDemoCommand(Guid AssignmentId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record RejectDemoCommand(Guid AssignmentId, string Reason) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record AssignQuantityCommand(Guid AssignmentId, int Quantity) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record FundAssignmentCommand(Guid AssignmentId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record ShipMaterialCommand(Guid AssignmentId, string TrackingCode) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record ReviewShipmentCommand(Guid AssignmentId, int AcceptedQuantity, string? Note) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

// ============ Yönetici / sistem komutları ============

public sealed record ResolveDisputeCommand(Guid AssignmentId, bool WorkerWins, string Note) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

/// <summary>Sözleşme servisinden gelen "contract.signed" olayı ile tetiklenir.</summary>
public sealed record MarkContractSignedCommand(Guid AssignmentId, Guid ContractId) : IRequest;

/// <summary>Arka plan işi: kabul süresi dolan partileri otomatik kabul eder.</summary>
public sealed record AutoAcceptExpiredShipmentsCommand : IRequest<int>;

public sealed class TrackingCodeValidators :
    AbstractValidator<ShipMaterialCommand>
{
    public TrackingCodeValidators() => RuleFor(x => x.TrackingCode).NotEmpty().MaximumLength(60);
}

public sealed class ShipProductValidator : AbstractValidator<ShipProductCommand>
{
    public ShipProductValidator() => RuleFor(x => x.TrackingCode).NotEmpty().MaximumLength(60);
}

// ============ Handler'lar ============

public sealed class ApplyToListingHandler(IAppDbContext db, ICurrentUser current,
    IOptions<Growth.LaunchOptions> launch) : IRequestHandler<ApplyToListingCommand, Guid>
{
    public async Task<Guid> Handle(ApplyToListingCommand c, CancellationToken ct)
    {
        Growth.PreLaunchGuard.EnsureOpen(launch, Growth.PreLaunchGuard.Apply);
        var listing = await db.Listings.FindAsync([c.ListingId], ct) ?? throw new NotFoundException("İlan", c.ListingId);

        var hasActive = await db.Assignments.AnyAsync(a => a.ListingId == c.ListingId && a.WorkerId == current.UserId
            && a.Status != AssignmentStatus.Closed, ct);
        if (hasActive) throw new ConflictException("Bu ilana zaten başvurdunuz.", "assignment.already_applied");

        var assignment = Assignment.Apply(listing, current.UserId, c.Quantity, c.Note);
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return assignment.Id;
    }
}

public sealed class AssignmentWorkflowHandlers(
    IAppDbContext db, ICurrentUser current, IClock clock, IPaymentGateway paymentGateway,
    SettlementService settlement, IOptions<PaymentOptions> paymentOptions) :
    IRequestHandler<SubmitDemoCommand>,
    IRequestHandler<ShipProductCommand>,
    IRequestHandler<WithdrawApplicationCommand>,
    IRequestHandler<OpenDisputeCommand>,
    IRequestHandler<AcceptRejectionCommand>,
    IRequestHandler<RequestDemoCommand>,
    IRequestHandler<ApproveDemoCommand>,
    IRequestHandler<RejectDemoCommand>,
    IRequestHandler<AssignQuantityCommand>,
    IRequestHandler<FundAssignmentCommand>,
    IRequestHandler<ShipMaterialCommand>,
    IRequestHandler<ReviewShipmentCommand>,
    IRequestHandler<ResolveDisputeCommand>
{
    // --- işçi ---
    public Task Handle(SubmitDemoCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.SubmitDemo(current.UserId, c.Reference, clock.UtcNow), ct);

    public Task Handle(ShipProductCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.ShipProduct(current.UserId, c.TrackingCode, clock.UtcNow), ct);

    public Task Handle(WithdrawApplicationCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.Withdraw(current.UserId), ct);

    public Task Handle(OpenDisputeCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.OpenDispute(current.UserId, c.Reason), ct);

    public async Task Handle(AcceptRejectionCommand c, CancellationToken ct)
    {
        var a = await Load(c.AssignmentId, ct);
        a.AcceptRejection(current.UserId);
        await settlement.SettleAsync(a, ct);
        await db.SaveChangesAsync(ct);
    }

    // --- firma ---
    public Task Handle(RequestDemoCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.RequestDemo(current.UserId), ct);

    public Task Handle(ApproveDemoCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.ApproveDemo(current.UserId), ct);

    public Task Handle(RejectDemoCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.RejectDemo(current.UserId, c.Reason), ct);

    public async Task Handle(AssignQuantityCommand c, CancellationToken ct)
    {
        var a = await Load(c.AssignmentId, ct);
        var listing = await db.Listings.FindAsync([a.ListingId], ct) ?? throw new NotFoundException("İlan", a.ListingId);
        a.AssignQuantity(current.UserId, listing, c.Quantity);
        await db.SaveChangesAsync(ct); // QuantityAssigned domain olayı -> outbox -> sözleşme servisi
    }

    public async Task Handle(FundAssignmentCommand c, CancellationToken ct)
    {
        var a = await Load(c.AssignmentId, ct);
        if (a.FirmId != current.UserId) throw new ForbiddenException();
        if (a.Status != AssignmentStatus.ContractSigned)
            throw new ConflictException("Ödeme, sözleşme iki tarafça imzalandıktan sonra yapılabilir.", "payment.contract_not_signed");

        var rate = paymentOptions.Value.CommissionRate;
        var total = Payment.CalculateTotalCharge(a.AssignedQuantity, a.UnitPrice, rate);
        var providerRef = await paymentGateway.HoldAsync(a.Id, total, ct);

        var payment = Payment.Hold(a.Id, a.FirmId, a.WorkerId, a.AssignedQuantity, a.UnitPrice, rate, providerRef);
        db.Payments.Add(payment);
        a.MarkFunded(current.UserId, payment.Id);
        await db.SaveChangesAsync(ct);
    }

    public Task Handle(ShipMaterialCommand c, CancellationToken ct) =>
        Mutate(c.AssignmentId, a => a.ShipMaterial(current.UserId, c.TrackingCode), ct);

    public async Task Handle(ReviewShipmentCommand c, CancellationToken ct)
    {
        var a = await Load(c.AssignmentId, ct);
        a.Review(current.UserId, c.AcceptedQuantity, c.Note);
        if (a.Status == AssignmentStatus.Accepted) await settlement.SettleAsync(a, ct);
        await db.SaveChangesAsync(ct);
    }

    // --- yönetici ---
    public async Task Handle(ResolveDisputeCommand c, CancellationToken ct)
    {
        var a = await Load(c.AssignmentId, ct);
        a.ResolveDispute(c.WorkerWins, c.Note);
        await settlement.SettleAsync(a, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task Mutate(Guid id, Action<Assignment> action, CancellationToken ct)
    {
        action(await Load(id, ct));
        await db.SaveChangesAsync(ct);
    }

    private async Task<Assignment> Load(Guid id, CancellationToken ct) =>
        await db.Assignments.FindAsync([id], ct) ?? throw new NotFoundException("Atama", id);
}

public sealed class SystemAssignmentHandlers(IAppDbContext db, IClock clock, SettlementService settlement) :
    IRequestHandler<MarkContractSignedCommand>,
    IRequestHandler<AutoAcceptExpiredShipmentsCommand, int>
{
    public async Task Handle(MarkContractSignedCommand c, CancellationToken ct)
    {
        var a = await db.Assignments.FindAsync([c.AssignmentId], ct) ?? throw new NotFoundException("Atama", c.AssignmentId);
        if (a.MarkContractSigned(c.ContractId)) await db.SaveChangesAsync(ct);
    }

    public async Task<int> Handle(AutoAcceptExpiredShipmentsCommand c, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var shipped = await db.Assignments.Where(a => a.Status == AssignmentStatus.Shipped).ToListAsync(ct);
        var expired = shipped.Where(a => a.IsAcceptanceWindowExpired(now)).ToList();

        foreach (var a in expired)
        {
            a.AutoAccept(now);
            await settlement.SettleAsync(a, ct);
        }
        if (expired.Count > 0) await db.SaveChangesAsync(ct);
        return expired.Count;
    }
}

/// <summary>
/// Kabul / red / uyuşmazlık sonrası parayı dağıtır ve kabul edilmeyen adedi ilana geri verir.
/// Kaydetmez; çağıran handler tek bir SaveChanges ile işlemi atomik tamamlar.
/// </summary>
public sealed class SettlementService(IAppDbContext db, IPaymentGateway gateway, IClock clock)
{
    public async Task SettleAsync(Assignment assignment, CancellationToken ct)
    {
        if (assignment.Status is not (AssignmentStatus.Accepted or AssignmentStatus.Refunded)) return;

        var payment = await db.Payments.FirstOrDefaultAsync(p => p.AssignmentId == assignment.Id, ct)
                      ?? throw new ConflictException("Bu atamaya ait ödeme bulunamadı.", "payment.not_found");

        payment.Settle(assignment.Status == AssignmentStatus.Refunded ? 0 : assignment.AcceptedQuantity, clock.UtcNow);
        await gateway.ReleaseAsync(payment.ProviderReference, payment.ReleasedToWorker, payment.ReleasedCommission,
            payment.RefundedToFirm, ct);

        if (assignment.Status == AssignmentStatus.Accepted) assignment.MarkPaid();

        var notDelivered = assignment.Status == AssignmentStatus.Refunded
            ? assignment.AssignedQuantity
            : assignment.AssignedQuantity - assignment.AcceptedQuantity;
        if (notDelivered > 0)
        {
            var listing = await db.Listings.FindAsync([assignment.ListingId], ct);
            if (listing?.Status is Domain.Listings.ListingStatus.Published or Domain.Listings.ListingStatus.Full)
                listing.Release(notDelivered); // firma bu adedi başka bir işçiye atayabilir
        }
    }
}
