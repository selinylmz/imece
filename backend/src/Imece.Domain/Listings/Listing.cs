using Imece.Domain.Common;

namespace Imece.Domain.Listings;

public enum ListingStatus
{
    Draft = 1,
    Published = 2,
    Full = 3,
    Completed = 4,
    Cancelled = 5
}

public enum ShippingPayer
{
    Firm = 1,
    Worker = 2
}

/// <summary>
/// Firmanın açtığı parça başı iş ilanı. Toplam adedin ne kadarının işçilere
/// atandığını takip eder; atanmış adet toplamı aşamaz.
/// </summary>
public sealed class Listing : AggregateRoot
{
    public Guid FirmId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public string? City { get; private set; }
    public string? RecipeUrl { get; private set; }
    /// <summary>İlan görselleri (yüklenen dosyaların kimlikleri). İlki kapak görselidir.</summary>
    public IReadOnlyList<Guid> ImageIds { get; private set; } = [];
    public int TotalQuantity { get; private set; }
    public int AssignedQuantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int MinPerWorker { get; private set; }
    public int MaxPerWorker { get; private set; }
    public DateOnly Deadline { get; private set; }
    public string QualityCriteria { get; private set; } = default!;
    public ShippingPayer ShippingPayer { get; private set; }
    public int AcceptanceDays { get; private set; }
    public ListingStatus Status { get; private set; }

    public int RemainingQuantity => TotalQuantity - AssignedQuantity;

    private Listing() { }

    public static Listing Create(
        Guid firmId, string title, string description, string category, string? city,
        string? recipeUrl, IReadOnlyList<Guid> imageIds, int totalQuantity, decimal unitPrice,
        int minPerWorker, int maxPerWorker, DateOnly deadline, string qualityCriteria,
        ShippingPayer shippingPayer, int acceptanceDays, DateOnly today)
    {
        Guard.Against(totalQuantity <= 0, "listing.invalid_quantity", "Toplam adet sıfırdan büyük olmalı.");
        Guard.Against(unitPrice <= 0, "listing.invalid_price", "Birim fiyat sıfırdan büyük olmalı.");
        Guard.Against(minPerWorker <= 0 || minPerWorker > maxPerWorker, "listing.invalid_range",
            "Kişi başı minimum adet, maksimumdan büyük olamaz.");
        Guard.Against(maxPerWorker > totalQuantity, "listing.invalid_range",
            "Kişi başı maksimum adet, toplam adedi aşamaz.");
        Guard.Against(deadline <= today, "listing.invalid_deadline", "Teslim tarihi ileri bir tarih olmalı.");
        Guard.Against(acceptanceDays is < 1 or > 14, "listing.invalid_acceptance_days",
            "Kabul süresi 1 ile 14 gün arasında olmalı.");
        EnsureValidImages(imageIds);

        return new Listing
        {
            FirmId = firmId,
            Title = title,
            Description = description,
            Category = category,
            City = city,
            RecipeUrl = recipeUrl,
            ImageIds = imageIds.ToList(),
            TotalQuantity = totalQuantity,
            UnitPrice = unitPrice,
            MinPerWorker = minPerWorker,
            MaxPerWorker = maxPerWorker,
            Deadline = deadline,
            QualityCriteria = qualityCriteria,
            ShippingPayer = shippingPayer,
            AcceptanceDays = acceptanceDays,
            Status = ListingStatus.Draft
        };
    }

    public const int MaxImages = 6;

    /// <summary>Görselleri değiştirir (ekleme, çıkarma, sıralama). Sıra korunur; ilki kapak olur.</summary>
    public void ReplaceImages(IReadOnlyList<Guid> imageIds)
    {
        Guard.Against(Status is not (ListingStatus.Draft or ListingStatus.Published or ListingStatus.Full),
            "listing.invalid_state", "Kapanmış bir ilanın görselleri değiştirilemez.");
        EnsureValidImages(imageIds);
        ImageIds = imageIds.ToList();
    }

    private static void EnsureValidImages(IReadOnlyList<Guid> imageIds)
    {
        Guard.Against(imageIds.Count > MaxImages, "listing.too_many_images",
            $"Bir ilana en fazla {MaxImages} görsel eklenebilir.", new { max = MaxImages });
        Guard.Against(imageIds.Distinct().Count() != imageIds.Count, "listing.duplicate_image",
            "Aynı görsel birden fazla kez eklenemez.");
    }

    public void Publish()
    {
        Guard.Against(Status != ListingStatus.Draft, "listing.invalid_state", "Yalnızca taslak ilan yayınlanabilir.");
        Status = ListingStatus.Published;
    }

    public void Cancel()
    {
        Guard.Against(Status is not (ListingStatus.Draft or ListingStatus.Published), "listing.invalid_state",
            "Bu ilan artık iptal edilemez.");
        Guard.Against(AssignedQuantity > 0, "listing.has_assignments",
            "Adet ataması yapılmış bir ilan iptal edilemez.");
        Status = ListingStatus.Cancelled;
    }

    public void EnsureAcceptsApplicationFor(int quantity)
    {
        Guard.Against(Status != ListingStatus.Published, "listing.not_open", "İlan başvuruya açık değil.");
        Guard.Against(quantity < MinPerWorker || quantity > MaxPerWorker, "listing.quantity_out_of_range",
            $"Taahhüt edilen adet {MinPerWorker} ile {MaxPerWorker} arasında olmalı.", new { min = MinPerWorker, max = MaxPerWorker });
        Guard.Against(quantity > RemainingQuantity, "listing.insufficient_quantity",
            $"İlanda yalnızca {RemainingQuantity} adet kaldı.", new { remaining = RemainingQuantity });
    }

    public void Reserve(int quantity)
    {
        Guard.Against(Status != ListingStatus.Published, "listing.not_open", "İlan atamaya açık değil.");
        Guard.Against(quantity <= 0 || quantity > RemainingQuantity, "listing.insufficient_quantity",
            $"Atanabilecek en fazla adet {RemainingQuantity}.", new { remaining = RemainingQuantity });

        AssignedQuantity += quantity;
        if (AssignedQuantity == TotalQuantity) Status = ListingStatus.Full;
    }

    /// <summary>Reddedilen / iade edilen adet ilana geri döner.</summary>
    public void Release(int quantity)
    {
        Guard.Against(quantity <= 0 || quantity > AssignedQuantity, "listing.invalid_release", "Geçersiz iade adedi.");
        AssignedQuantity -= quantity;
        if (Status == ListingStatus.Full) Status = ListingStatus.Published;
    }

    public void Complete()
    {
        Guard.Against(Status is not (ListingStatus.Full or ListingStatus.Published), "listing.invalid_state",
            "Bu ilan tamamlanamaz.");
        Status = ListingStatus.Completed;
    }
}
