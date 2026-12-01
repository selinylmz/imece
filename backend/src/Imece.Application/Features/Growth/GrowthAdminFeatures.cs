using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Growth;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Growth;

public sealed record CountRow(string Name, int Count);

/// <summary>Kanal bazında huni: kaç ziyaretçi geldi, kaçı ön kayıt yaptı, kaçı telefonunu doğruladı, kaç firma talebi geldi.</summary>
public sealed record SourceRow(string Source, int Visitors, int Waitlist, int Verified, int Leads);

public sealed record DailyRow(DateOnly Date, int Visitors, int Waitlist, int Leads);

public sealed record GrowthSummaryDto(
    bool PreLaunch,
    int Visitors,
    int WaitlistTotal,
    int WaitlistVerified,
    int WeeklyHoursTotal,
    int LeadsTotal,
    int LeadsInProgress,
    int LeadsCompleted,
    long LeadQuantityTotal,
    decimal LeadValueTotal,
    IReadOnlyList<SourceRow> Sources,
    IReadOnlyList<CountRow> Cities,
    IReadOnlyList<CountRow> Categories,
    IReadOnlyList<DailyRow> Daily);

public sealed record WaitlistDto(Guid Id, string FullName, string PhoneNumber, string City, string Categories,
    int WeeklyHours, bool PhoneVerified, string? Source, string? Campaign, DateTime CreatedAt);

public sealed record FirmLeadDto(Guid Id, string CompanyName, string ContactName, string PhoneNumber, string City,
    string Category, string ProductDescription, int Quantity, decimal? TargetUnitPrice, decimal? EstimatedValue,
    DateOnly? NeededBy, string? Notes, string Status, string? AdminNote, string? Source, string? Campaign, DateTime CreatedAt);

public sealed record GetGrowthSummaryQuery : IRequest<GrowthSummaryDto>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed record GetWaitlistQuery : IRequest<IReadOnlyList<WaitlistDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed record GetFirmLeadsQuery : IRequest<IReadOnlyList<FirmLeadDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed record UpdateLeadStatusCommand(Guid LeadId, LeadStatus Status, string? Note) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Admin;
}

public sealed class GrowthAdminHandlers(IAppDbContext db, IClock clock, Microsoft.Extensions.Options.IOptions<LaunchOptions> launch) :
    IRequestHandler<GetGrowthSummaryQuery, GrowthSummaryDto>,
    IRequestHandler<GetWaitlistQuery, IReadOnlyList<WaitlistDto>>,
    IRequestHandler<GetFirmLeadsQuery, IReadOnlyList<FirmLeadDto>>,
    IRequestHandler<UpdateLeadStatusCommand>
{
    private const string Direct = "(doğrudan)";
    private const int DailyWindow = 14;

    public async Task<GrowthSummaryDto> Handle(GetGrowthSummaryQuery q, CancellationToken ct)
    {
        // Ön kayıt dönemindeki veri küçüktür (binlerce satır); okunabilirlik için hesaplama bellekte yapılır.
        var visits = await db.LandingVisits.AsNoTracking()
            .Select(v => new { v.VisitorId, v.UtmSource, v.VisitedAt }).ToListAsync(ct);
        var waitlist = await db.WaitlistEntries.AsNoTracking()
            .Select(w => new { w.City, w.Categories, w.WeeklyHours, w.UtmSource, w.PhoneVerifiedAt, w.CreatedAt }).ToListAsync(ct);
        var leads = await db.FirmLeads.AsNoTracking()
            .Select(l => new { l.Status, l.Quantity, l.TargetUnitPrice, l.UtmSource, l.CreatedAt }).ToListAsync(ct);

        static string Src(string? s) => s ?? Direct;

        var sources = visits.Select(v => Src(v.UtmSource))
            .Concat(waitlist.Select(w => Src(w.UtmSource)))
            .Concat(leads.Select(l => Src(l.UtmSource)))
            .Distinct()
            .Select(s => new SourceRow(s,
                visits.Where(v => Src(v.UtmSource) == s).Select(v => v.VisitorId).Distinct().Count(),
                waitlist.Count(w => Src(w.UtmSource) == s),
                waitlist.Count(w => Src(w.UtmSource) == s && w.PhoneVerifiedAt != null),
                leads.Count(l => Src(l.UtmSource) == s)))
            .OrderByDescending(r => r.Waitlist + r.Leads * 10)
            .ToList();

        var cities = waitlist.GroupBy(w => w.City).Select(g => new CountRow(g.Key, g.Count()))
            .OrderByDescending(c => c.Count).Take(15).ToList();

        var categories = waitlist.SelectMany(w => w.Categories.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .GroupBy(c => c).Select(g => new CountRow(g.Key, g.Count()))
            .OrderByDescending(c => c.Count).ToList();

        var today = clock.Today;
        var daily = Enumerable.Range(0, DailyWindow).Select(i => today.AddDays(-(DailyWindow - 1) + i))
            .Select(d => new DailyRow(d,
                visits.Where(v => DateOnly.FromDateTime(v.VisitedAt) == d).Select(v => v.VisitorId).Distinct().Count(),
                waitlist.Count(w => DateOnly.FromDateTime(w.CreatedAt) == d),
                leads.Count(l => DateOnly.FromDateTime(l.CreatedAt) == d)))
            .ToList();

        return new GrowthSummaryDto(
            launch.Value.PreLaunchMode,
            visits.Select(v => v.VisitorId).Distinct().Count(),
            waitlist.Count,
            waitlist.Count(w => w.PhoneVerifiedAt != null),
            waitlist.Sum(w => w.WeeklyHours),
            leads.Count,
            leads.Count(l => l.Status is LeadStatus.Contacted or LeadStatus.Matched),
            leads.Count(l => l.Status == LeadStatus.Completed),
            leads.Sum(l => (long)l.Quantity),
            leads.Where(l => l.TargetUnitPrice != null).Sum(l => l.TargetUnitPrice!.Value * l.Quantity),
            sources, cities, categories, daily);
    }

    public async Task<IReadOnlyList<WaitlistDto>> Handle(GetWaitlistQuery q, CancellationToken ct) =>
        await db.WaitlistEntries.AsNoTracking().OrderByDescending(w => w.CreatedAt).Take(500)
            .Select(w => new WaitlistDto(w.Id, w.FullName, w.PhoneNumber, w.City, w.Categories, w.WeeklyHours,
                w.PhoneVerifiedAt != null, w.UtmSource, w.UtmCampaign, w.CreatedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<FirmLeadDto>> Handle(GetFirmLeadsQuery q, CancellationToken ct) =>
        await db.FirmLeads.AsNoTracking().OrderByDescending(l => l.CreatedAt)
            .Select(l => new FirmLeadDto(l.Id, l.CompanyName, l.ContactName, l.PhoneNumber, l.City, l.Category,
                l.ProductDescription, l.Quantity, l.TargetUnitPrice, l.TargetUnitPrice * l.Quantity, l.NeededBy, l.Notes,
                l.Status.ToString(), l.AdminNote, l.UtmSource, l.UtmCampaign, l.CreatedAt))
            .ToListAsync(ct);

    public async Task Handle(UpdateLeadStatusCommand cmd, CancellationToken ct)
    {
        var lead = await db.FirmLeads.FindAsync([cmd.LeadId], ct) ?? throw new NotFoundException("Firma talebi", cmd.LeadId);
        lead.ChangeStatus(cmd.Status, cmd.Note, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
