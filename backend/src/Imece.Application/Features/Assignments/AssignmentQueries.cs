using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Assignments;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Assignments;

public sealed record PaymentSummaryDto(decimal TotalCharged, decimal GrossAmount, decimal CommissionAmount,
    decimal ReleasedToWorker, decimal RefundedToFirm, string Status);

public sealed record AssignmentDto(
    Guid Id, Guid ListingId, string ListingTitle, Guid FirmId, string FirmName, Guid WorkerId, string WorkerName,
    double? WorkerRating, string Status, int RequestedQuantity, int AssignedQuantity, int AcceptedQuantity,
    decimal UnitPrice, DateOnly Deadline, int AcceptanceDays, string? WorkerNote, string? DemoReference,
    DateTime? DemoSubmittedAt, Guid? ContractId, string? MaterialTrackingCode, string? ProductTrackingCode,
    DateTime? ShippedAt, string? ReviewNote, string? DisputeReason, string? ResolutionNote, bool IsLate,
    bool CanRate, DateTime CreatedAt, PaymentSummaryDto? Payment);

/// <summary>Atama listelerini tek bir sorgu modeliyle üretir (CQRS okuma tarafı).</summary>
public sealed class AssignmentReadModel(IAppDbContext db, ICurrentUser current, IClock clock)
{
    public async Task<List<AssignmentDto>> QueryAsync(IQueryable<Assignment> source, CancellationToken ct)
    {
        var rows = await (
            from a in source.AsNoTracking()
            join l in db.Listings on a.ListingId equals l.Id
            join f in db.Users on a.FirmId equals f.Id
            join w in db.Users on a.WorkerId equals w.Id
            orderby a.CreatedAt descending
            select new
            {
                A = a,
                ListingTitle = l.Title,
                FirmName = f.CompanyName ?? f.FullName,
                WorkerName = w.FullName,
                WorkerRating = db.Ratings.Where(r => r.ToUserId == a.WorkerId).Average(r => (double?)r.Score),
                Payment = db.Payments.FirstOrDefault(p => p.AssignmentId == a.Id),
                Rated = db.Ratings.Any(r => r.AssignmentId == a.Id && r.FromUserId == current.UserId)
            }).ToListAsync(ct);

        var today = clock.Today;
        return rows.Select(r => new AssignmentDto(
            r.A.Id, r.A.ListingId, r.ListingTitle, r.A.FirmId, r.FirmName, r.A.WorkerId, r.WorkerName, r.WorkerRating,
            r.A.Status.ToString(), r.A.RequestedQuantity, r.A.AssignedQuantity, r.A.AcceptedQuantity, r.A.UnitPrice,
            r.A.Deadline, r.A.AcceptanceDays, r.A.WorkerNote, r.A.DemoReference, r.A.DemoSubmittedAt, r.A.ContractId,
            r.A.MaterialTrackingCode, r.A.ProductTrackingCode, r.A.ShippedAt, r.A.ReviewNote, r.A.DisputeReason,
            r.A.ResolutionNote, r.A.IsLate(today),
            CanRate: r.A.Status == AssignmentStatus.Paid && !r.Rated,
            r.A.CreatedAt,
            r.Payment is null ? null : new PaymentSummaryDto(r.Payment.TotalCharged, r.Payment.GrossAmount,
                r.Payment.CommissionAmount, r.Payment.ReleasedToWorker, r.Payment.RefundedToFirm, r.Payment.Status.ToString())
        )).ToList();
    }
}

public sealed record GetMyAssignmentsQuery : IRequest<IReadOnlyList<AssignmentDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Worker;
}

public sealed record GetListingAssignmentsQuery(Guid ListingId) : IRequest<IReadOnlyList<AssignmentDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record GetAssignmentQuery(Guid AssignmentId) : IRequest<AssignmentDto>;

public sealed record GetDisputesQuery : IRequest<IReadOnlyList<AssignmentDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed class AssignmentQueryHandlers(IAppDbContext db, ICurrentUser current, AssignmentReadModel readModel) :
    IRequestHandler<GetMyAssignmentsQuery, IReadOnlyList<AssignmentDto>>,
    IRequestHandler<GetListingAssignmentsQuery, IReadOnlyList<AssignmentDto>>,
    IRequestHandler<GetAssignmentQuery, AssignmentDto>,
    IRequestHandler<GetDisputesQuery, IReadOnlyList<AssignmentDto>>
{
    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetMyAssignmentsQuery q, CancellationToken ct) =>
        await readModel.QueryAsync(db.Assignments.Where(a => a.WorkerId == current.UserId), ct);

    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetListingAssignmentsQuery q, CancellationToken ct)
    {
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == q.ListingId, ct)
                      ?? throw new NotFoundException("İlan", q.ListingId);
        if (listing.FirmId != current.UserId) throw new ForbiddenException();
        return await readModel.QueryAsync(db.Assignments.Where(a => a.ListingId == q.ListingId), ct);
    }

    public async Task<AssignmentDto> Handle(GetAssignmentQuery q, CancellationToken ct)
    {
        var dto = (await readModel.QueryAsync(db.Assignments.Where(a => a.Id == q.AssignmentId), ct)).FirstOrDefault()
                  ?? throw new NotFoundException("Atama", q.AssignmentId);
        var isParty = dto.FirmId == current.UserId || dto.WorkerId == current.UserId;
        if (!isParty && current.Role != UserRole.Admin) throw new ForbiddenException();
        return dto;
    }

    public async Task<IReadOnlyList<AssignmentDto>> Handle(GetDisputesQuery q, CancellationToken ct) =>
        await readModel.QueryAsync(db.Assignments.Where(a => a.Status == AssignmentStatus.Disputed), ct);
}
