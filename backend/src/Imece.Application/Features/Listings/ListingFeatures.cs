using FluentValidation;
using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Application.Features.Files;
using Imece.Domain.Listings;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Listings;

public sealed record ListingDto(
    Guid Id, Guid FirmId, string FirmName, double? FirmRating, string Title, string Description, string Category,
    string? City, string? RecipeUrl, IReadOnlyList<Guid> ImageIds, int TotalQuantity, int AssignedQuantity, int RemainingQuantity,
    decimal UnitPrice, int MinPerWorker, int MaxPerWorker, DateOnly Deadline, string QualityCriteria,
    string ShippingPayer, int AcceptanceDays, string Status, DateTime CreatedAt)
{
    /// <summary>Kaynak gösterilmesi gereken görseller (serbest lisanslı fotoğraflar): görsel kimliği → fotoğrafçı/lisans.</summary>
    public IReadOnlyDictionary<Guid, ImageCreditDto> ImageCredits { get; init; } = new Dictionary<Guid, ImageCreditDto>();
}

public sealed record ImageCreditDto(string Credit, string? SourceUrl);

internal static class ListingProjection
{
    public static IQueryable<ListingDto> ToDto(this IQueryable<Listing> listings, IAppDbContext db) =>
        from l in listings
        join f in db.Users on l.FirmId equals f.Id
        select new ListingDto(
            l.Id, l.FirmId, f.CompanyName ?? f.FullName,
            db.Ratings.Where(r => r.ToUserId == l.FirmId).Average(r => (double?)r.Score),
            l.Title, l.Description, l.Category, l.City, l.RecipeUrl, l.ImageIds,
            l.TotalQuantity, l.AssignedQuantity, l.TotalQuantity - l.AssignedQuantity,
            l.UnitPrice, l.MinPerWorker, l.MaxPerWorker, l.Deadline, l.QualityCriteria,
            l.ShippingPayer.ToString(), l.AcceptanceDays, l.Status.ToString(), l.CreatedAt);
}

// ---------------- İlan oluşturma ----------------

public sealed record CreateListingCommand(
    string Title, string Description, string Category, string? City, string? RecipeUrl, IReadOnlyList<Guid>? ImageIds,
    int TotalQuantity, decimal UnitPrice, int MinPerWorker, int MaxPerWorker, DateOnly Deadline,
    string QualityCriteria, ShippingPayer ShippingPayer, int AcceptanceDays, bool PublishNow)
    : IRequest<Guid>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed class CreateListingValidator : AbstractValidator<CreateListingCommand>
{
    public CreateListingValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(60);
        RuleFor(x => x.QualityCriteria).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.TotalQuantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.ShippingPayer).IsInEnum();
    }
}

public sealed class CreateListingHandler(IAppDbContext db, ICurrentUser current, IClock clock)
    : IRequestHandler<CreateListingCommand, Guid>
{
    public async Task<Guid> Handle(CreateListingCommand c, CancellationToken ct)
    {
        var firm = await db.Users.FindAsync([current.UserId], ct) ?? throw new NotFoundException("Firma", current.UserId);
        if (!firm.IsApproved) throw new ForbiddenException("Firma hesabınız henüz yönetici tarafından onaylanmadı.", "firm.not_approved");

        var imageIds = c.ImageIds ?? [];
        // Sayı/tekrar kuralı domain'de (Listing.Create); sahiplik kontrolü burada, çünkü veritabanı gerekir.
        await ListingImageBinder.AttachAsync(db, firm.Id, imageIds, clock.UtcNow, null, ct);

        var listing = Listing.Create(firm.Id, c.Title.Trim(), c.Description, c.Category, c.City, c.RecipeUrl, imageIds,
            c.TotalQuantity, c.UnitPrice, c.MinPerWorker, c.MaxPerWorker, c.Deadline, c.QualityCriteria,
            c.ShippingPayer, c.AcceptanceDays, clock.Today);
        if (c.PublishNow) listing.Publish();

        db.Listings.Add(listing);
        await db.SaveChangesAsync(ct);
        return listing.Id;
    }
}

// ---------------- Yayınlama / iptal ----------------

public sealed record PublishListingCommand(Guid ListingId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed record CancelListingCommand(Guid ListingId) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed class ListingStateHandlers(IAppDbContext db, ICurrentUser current)
    : IRequestHandler<PublishListingCommand>, IRequestHandler<CancelListingCommand>
{
    public async Task Handle(PublishListingCommand c, CancellationToken ct)
    {
        (await LoadOwned(c.ListingId, ct)).Publish();
        await db.SaveChangesAsync(ct);
    }

    public async Task Handle(CancelListingCommand c, CancellationToken ct)
    {
        (await LoadOwned(c.ListingId, ct)).Cancel();
        await db.SaveChangesAsync(ct);
    }

    private async Task<Listing> LoadOwned(Guid id, CancellationToken ct)
    {
        var listing = await db.Listings.FindAsync([id], ct) ?? throw new NotFoundException("İlan", id);
        if (listing.FirmId != current.UserId) throw new ForbiddenException();
        return listing;
    }
}

// ---------------- Görselleri güncelleme ----------------

/// <summary>Görsel ekleme, çıkarma ve sıralama tek istekte: istenen son liste gönderilir (ilki kapak).</summary>
public sealed record UpdateListingImagesCommand(Guid ListingId, IReadOnlyList<Guid> ImageIds) : IRequest, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed class UpdateListingImagesHandler(IAppDbContext db, ICurrentUser current, IClock clock)
    : IRequestHandler<UpdateListingImagesCommand>
{
    public async Task Handle(UpdateListingImagesCommand c, CancellationToken ct)
    {
        var listing = await db.Listings.FindAsync([c.ListingId], ct) ?? throw new NotFoundException("İlan", c.ListingId);
        if (listing.FirmId != current.UserId) throw new ForbiddenException();

        var before = listing.ImageIds.ToList();
        await ListingImageBinder.AttachAsync(db, listing.FirmId, c.ImageIds, clock.UtcNow, before, ct);
        listing.ReplaceImages(c.ImageIds);
        await ListingImageBinder.DetachAsync(db, before.Except(c.ImageIds), ct);
        await db.SaveChangesAsync(ct);
    }
}

// ---------------- Sorgular ----------------

public sealed record SearchListingsQuery(string? Search, string? Category, string? City) : IRequest<IReadOnlyList<ListingDto>>;

public sealed class SearchListingsHandler(IAppDbContext db) : IRequestHandler<SearchListingsQuery, IReadOnlyList<ListingDto>>
{
    public async Task<IReadOnlyList<ListingDto>> Handle(SearchListingsQuery q, CancellationToken ct)
    {
        var query = db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(term) || l.Description.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(q.Category)) query = query.Where(l => l.Category == q.Category);
        if (!string.IsNullOrWhiteSpace(q.City)) query = query.Where(l => l.City == q.City);

        return await query.OrderBy(l => l.Deadline).ToDto(db).Take(100).ToListAsync(ct);
    }
}

public sealed record GetListingQuery(Guid ListingId) : IRequest<ListingDto>;

public sealed class GetListingHandler(IAppDbContext db) : IRequestHandler<GetListingQuery, ListingDto>
{
    public async Task<ListingDto> Handle(GetListingQuery q, CancellationToken ct)
    {
        var dto = await db.Listings.AsNoTracking().Where(l => l.Id == q.ListingId).ToDto(db).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("İlan", q.ListingId);
        if (dto.ImageIds.Count == 0) return dto;

        var ids = dto.ImageIds.ToList();
        var credits = await db.StoredFiles.AsNoTracking()
            .Where(f => ids.Contains(f.Id) && f.Credit != null)
            .ToDictionaryAsync(f => f.Id, f => new ImageCreditDto(f.Credit!, f.SourceUrl), ct);
        return dto with { ImageCredits = credits };
    }
}

public sealed record GetMyListingsQuery : IRequest<IReadOnlyList<ListingDto>>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed class GetMyListingsHandler(IAppDbContext db, ICurrentUser current)
    : IRequestHandler<GetMyListingsQuery, IReadOnlyList<ListingDto>>
{
    public async Task<IReadOnlyList<ListingDto>> Handle(GetMyListingsQuery q, CancellationToken ct) =>
        await db.Listings.AsNoTracking().Where(l => l.FirmId == current.UserId)
            .OrderByDescending(l => l.CreatedAt).ToDto(db).ToListAsync(ct);
}
