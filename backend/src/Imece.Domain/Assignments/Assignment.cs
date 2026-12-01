using Imece.Domain.Common;
using Imece.Domain.Listings;

namespace Imece.Domain.Assignments;

public enum AssignmentStatus
{
    Applied = 1,
    DemoRequested = 2,
    DemoApproved = 3,
    QuantityAssigned = 4,
    ContractSigned = 5,
    Funded = 6,
    InProduction = 7,
    Shipped = 8,
    Accepted = 9,
    Paid = 10,
    Rejected = 11,
    Disputed = 12,
    Refunded = 13,
    Closed = 14
}

/// <summary>
/// Bir işçinin bir ilandaki başvurusu ve sonrasındaki tüm yaşam döngüsü (iş analizi, bölüm 6).
/// Bütün durum geçişleri bu sınıfın metotlarından geçer; geçersiz geçiş DomainException fırlatır.
/// İlandan gelen ticari koşullar (birim fiyat, deadline, kabul süresi) başvuru anında kopyalanır,
/// böylece sözleşmeye giren koşullar sonradan değişmez.
/// </summary>
public sealed class Assignment : AggregateRoot
{
    public Guid ListingId { get; private set; }
    public Guid FirmId { get; private set; }
    public Guid WorkerId { get; private set; }
    public AssignmentStatus Status { get; private set; }

    public int RequestedQuantity { get; private set; }
    public int AssignedQuantity { get; private set; }
    public int AcceptedQuantity { get; private set; }
    public string? WorkerNote { get; private set; }

    public decimal UnitPrice { get; private set; }
    public DateOnly Deadline { get; private set; }
    public int AcceptanceDays { get; private set; }

    public string? DemoReference { get; private set; }
    public DateTime? DemoSubmittedAt { get; private set; }
    public Guid? ContractId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public string? MaterialTrackingCode { get; private set; }
    public string? ProductTrackingCode { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    public string? ReviewNote { get; private set; }
    public string? DisputeReason { get; private set; }
    public string? ResolutionNote { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public int RejectedQuantity => Status is AssignmentStatus.Accepted or AssignmentStatus.Paid
        or AssignmentStatus.Rejected or AssignmentStatus.Disputed or AssignmentStatus.Refunded
        ? AssignedQuantity - AcceptedQuantity
        : 0;

    private Assignment() { }

    public static Assignment Apply(Listing listing, Guid workerId, int quantity, string? note)
    {
        listing.EnsureAcceptsApplicationFor(quantity);

        return new Assignment
        {
            ListingId = listing.Id,
            FirmId = listing.FirmId,
            WorkerId = workerId,
            RequestedQuantity = quantity,
            WorkerNote = note,
            UnitPrice = listing.UnitPrice,
            Deadline = listing.Deadline,
            AcceptanceDays = listing.AcceptanceDays,
            Status = AssignmentStatus.Applied
        };
    }

    // ---- Demo süreci ----

    public void RequestDemo(Guid firmId)
    {
        EnsureFirm(firmId);
        TransitionFrom(AssignmentStatus.DemoRequested, AssignmentStatus.Applied);
    }

    public void SubmitDemo(Guid workerId, string reference, DateTime now)
    {
        EnsureWorker(workerId);
        EnsureStatus(AssignmentStatus.DemoRequested);
        Guard.Against(string.IsNullOrWhiteSpace(reference), "assignment.demo_required",
            "Demo için kargo kodu veya fotoğraf bağlantısı gerekli.");
        DemoReference = reference;
        DemoSubmittedAt = now;
        Touch();
    }

    public void ApproveDemo(Guid firmId)
    {
        EnsureFirm(firmId);
        Guard.Against(DemoSubmittedAt is null, "assignment.demo_missing", "İşçi henüz demo göndermedi.");
        TransitionFrom(AssignmentStatus.DemoApproved, AssignmentStatus.DemoRequested);
    }

    public void RejectDemo(Guid firmId, string reason)
    {
        EnsureFirm(firmId);
        ReviewNote = reason;
        TransitionFrom(AssignmentStatus.Closed, AssignmentStatus.Applied, AssignmentStatus.DemoRequested);
    }

    public void Withdraw(Guid workerId)
    {
        EnsureWorker(workerId);
        TransitionFrom(AssignmentStatus.Closed,
            AssignmentStatus.Applied, AssignmentStatus.DemoRequested, AssignmentStatus.DemoApproved);
    }

    // ---- Atama ve sözleşme ----

    public void AssignQuantity(Guid firmId, Listing listing, int quantity)
    {
        EnsureFirm(firmId);
        Guard.Against(listing.Id != ListingId, "assignment.listing_mismatch", "İlan eşleşmiyor.");
        EnsureStatus(AssignmentStatus.DemoApproved);

        listing.Reserve(quantity);
        AssignedQuantity = quantity;
        TransitionFrom(AssignmentStatus.QuantityAssigned, AssignmentStatus.DemoApproved);

        Raise(new QuantityAssignedDomainEvent(Id, ListingId, FirmId, WorkerId, quantity, UnitPrice, Deadline, AcceptanceDays));
    }

    /// <summary>Sözleşme servisi iki tarafın da imzaladığını bildirdiğinde çağrılır. Idempotent'tir.</summary>
    public bool MarkContractSigned(Guid contractId)
    {
        if (Status != AssignmentStatus.QuantityAssigned && ContractId == contractId) return false;
        ContractId = contractId;
        TransitionFrom(AssignmentStatus.ContractSigned, AssignmentStatus.QuantityAssigned);
        return true;
    }

    // ---- Ödeme, üretim, teslim ----

    public decimal GrossAmount => AssignedQuantity * UnitPrice;

    public void MarkFunded(Guid firmId, Guid paymentId)
    {
        EnsureFirm(firmId);
        PaymentId = paymentId;
        TransitionFrom(AssignmentStatus.Funded, AssignmentStatus.ContractSigned);
    }

    public void ShipMaterial(Guid firmId, string trackingCode)
    {
        EnsureFirm(firmId);
        MaterialTrackingCode = trackingCode;
        TransitionFrom(AssignmentStatus.InProduction, AssignmentStatus.Funded);
    }

    public void ShipProduct(Guid workerId, string trackingCode, DateTime now)
    {
        EnsureWorker(workerId);
        ProductTrackingCode = trackingCode;
        ShippedAt = now;
        TransitionFrom(AssignmentStatus.Shipped, AssignmentStatus.InProduction);
    }

    public bool IsLate(DateOnly today) =>
        today > Deadline && Status is AssignmentStatus.QuantityAssigned or AssignmentStatus.ContractSigned
            or AssignmentStatus.Funded or AssignmentStatus.InProduction;

    // ---- Kabul / red ----

    public void Review(Guid firmId, int acceptedQuantity, string? note)
    {
        EnsureFirm(firmId);
        ApplyReview(acceptedQuantity, note);
    }

    public bool IsAcceptanceWindowExpired(DateTime now) =>
        Status == AssignmentStatus.Shipped && ShippedAt is not null && now > ShippedAt.Value.AddDays(AcceptanceDays);

    /// <summary>Kabul süresi dolan partiler otomatik olarak tamamen kabul edilir (analiz, FR-12).</summary>
    public void AutoAccept(DateTime now)
    {
        Guard.Against(!IsAcceptanceWindowExpired(now), "assignment.window_open", "Kabul süresi henüz dolmadı.");
        ApplyReview(AssignedQuantity, "Kabul süresi dolduğu için otomatik kabul edildi.");
    }

    private void ApplyReview(int acceptedQuantity, string? note)
    {
        EnsureStatus(AssignmentStatus.Shipped);
        Guard.Against(acceptedQuantity < 0 || acceptedQuantity > AssignedQuantity, "assignment.invalid_accepted_quantity",
            $"Kabul edilen adet 0 ile {AssignedQuantity} arasında olmalı.", new { max = AssignedQuantity });
        Guard.Against(acceptedQuantity < AssignedQuantity && string.IsNullOrWhiteSpace(note), "assignment.reason_required",
            "Kısmi kabul veya redde gerekçe zorunludur.");

        AcceptedQuantity = acceptedQuantity;
        ReviewNote = note;
        TransitionFrom(acceptedQuantity > 0 ? AssignmentStatus.Accepted : AssignmentStatus.Rejected, AssignmentStatus.Shipped);
    }

    public void MarkPaid() => TransitionFrom(AssignmentStatus.Paid, AssignmentStatus.Accepted);

    // ---- Uyuşmazlık ----

    public void OpenDispute(Guid workerId, string reason)
    {
        EnsureWorker(workerId);
        Guard.Against(string.IsNullOrWhiteSpace(reason), "assignment.reason_required", "Uyuşmazlık gerekçesi zorunludur.");
        DisputeReason = reason;
        TransitionFrom(AssignmentStatus.Disputed, AssignmentStatus.Rejected);
    }

    public void AcceptRejection(Guid workerId)
    {
        EnsureWorker(workerId);
        TransitionFrom(AssignmentStatus.Refunded, AssignmentStatus.Rejected);
    }

    public void ResolveDispute(bool workerWins, string note)
    {
        EnsureStatus(AssignmentStatus.Disputed);
        ResolutionNote = note;
        if (workerWins)
        {
            AcceptedQuantity = AssignedQuantity;
            TransitionFrom(AssignmentStatus.Accepted, AssignmentStatus.Disputed);
        }
        else
        {
            TransitionFrom(AssignmentStatus.Refunded, AssignmentStatus.Disputed);
        }
    }

    // ---- Yardımcılar ----

    private void TransitionFrom(AssignmentStatus target, params AssignmentStatus[] allowedFrom)
    {
        Guard.Against(!allowedFrom.Contains(Status), "assignment.invalid_transition",
            $"'{Status}' durumundan '{target}' durumuna geçilemez.", new { from = Status.ToString(), to = target.ToString() });
        var previous = Status;
        Status = target;
        Touch();
        Raise(new AssignmentStatusChangedDomainEvent(Id, FirmId, WorkerId, previous, target));
    }

    private void EnsureStatus(AssignmentStatus expected) =>
        Guard.Against(Status != expected, "assignment.invalid_state", $"Bu işlem için durum '{expected}' olmalı (şu an '{Status}').",
            new { expected = expected.ToString(), current = Status.ToString() });

    private void EnsureFirm(Guid firmId) =>
        Guard.Against(firmId != FirmId, "assignment.forbidden", "Bu atama üzerinde yetkiniz yok.");

    private void EnsureWorker(Guid workerId) =>
        Guard.Against(workerId != WorkerId, "assignment.forbidden", "Bu atama üzerinde yetkiniz yok.");

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}

public sealed record QuantityAssignedDomainEvent(
    Guid AssignmentId, Guid ListingId, Guid FirmId, Guid WorkerId,
    int Quantity, decimal UnitPrice, DateOnly Deadline, int AcceptanceDays) : IDomainEvent;

public sealed record AssignmentStatusChangedDomainEvent(
    Guid AssignmentId, Guid FirmId, Guid WorkerId,
    AssignmentStatus From, AssignmentStatus To) : IDomainEvent;
