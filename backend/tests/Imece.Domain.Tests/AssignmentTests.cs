using Imece.Domain.Assignments;
using Imece.Domain.Common;
using Imece.Domain.Listings;

namespace Imece.Domain.Tests;

public class AssignmentTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);
    private static readonly Guid FirmId = Guid.NewGuid();
    private static readonly Guid WorkerId = Guid.NewGuid();

    private static Listing PublishedListing(int total = 1000, int min = 50, int max = 200)
    {
        var listing = Listing.Create(FirmId, "Bebek patiği", "Açıklama", "Örgü", "İstanbul", null, null,
            total, 18m, min, max, Today.AddDays(30), "Demo ile aynı", ShippingPayer.Firm, 5, Today);
        listing.Publish();
        return listing;
    }

    private static (Listing, Assignment) ShippedAssignment(int quantity = 100)
    {
        var listing = PublishedListing();
        var a = Assignment.Apply(listing, WorkerId, quantity, null);
        a.RequestDemo(FirmId);
        a.SubmitDemo(WorkerId, "KARGO-123", DateTime.UtcNow);
        a.ApproveDemo(FirmId);
        a.AssignQuantity(FirmId, listing, quantity);
        a.MarkContractSigned(Guid.NewGuid());
        a.MarkFunded(FirmId, Guid.NewGuid());
        a.ShipMaterial(FirmId, "MALZEME-1");
        a.ShipProduct(WorkerId, "URUN-1", new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc));
        return (listing, a);
    }

    [Fact]
    public void Happy_path_reaches_shipped_and_reserves_listing_quantity()
    {
        var (listing, a) = ShippedAssignment(150);

        Assert.Equal(AssignmentStatus.Shipped, a.Status);
        Assert.Equal(150, listing.AssignedQuantity);
        Assert.Equal(850, listing.RemainingQuantity);
    }

    [Fact]
    public void Assigning_quantity_raises_integration_trigger_event()
    {
        var listing = PublishedListing();
        var a = Assignment.Apply(listing, WorkerId, 100, null);
        a.RequestDemo(FirmId);
        a.SubmitDemo(WorkerId, "foto", DateTime.UtcNow);
        a.ApproveDemo(FirmId);
        a.ClearDomainEvents();

        a.AssignQuantity(FirmId, listing, 80);

        var evt = Assert.Single(a.DomainEvents.OfType<QuantityAssignedDomainEvent>());
        Assert.Equal(80, evt.Quantity);
        Assert.Equal(18m, evt.UnitPrice);
    }

    [Fact]
    public void Cannot_skip_contract_and_fund_directly()
    {
        var listing = PublishedListing();
        var a = Assignment.Apply(listing, WorkerId, 100, null);
        a.RequestDemo(FirmId);
        a.SubmitDemo(WorkerId, "foto", DateTime.UtcNow);
        a.ApproveDemo(FirmId);
        a.AssignQuantity(FirmId, listing, 100);

        var ex = Assert.Throws<DomainException>(() => a.MarkFunded(FirmId, Guid.NewGuid()));
        Assert.Equal("assignment.invalid_transition", ex.Code);
    }

    [Fact]
    public void Demo_cannot_be_approved_before_worker_submits_it()
    {
        var a = Assignment.Apply(PublishedListing(), WorkerId, 100, null);
        a.RequestDemo(FirmId);

        Assert.Throws<DomainException>(() => a.ApproveDemo(FirmId));
    }

    [Fact]
    public void Another_firm_cannot_act_on_assignment()
    {
        var a = Assignment.Apply(PublishedListing(), WorkerId, 100, null);

        var ex = Assert.Throws<DomainException>(() => a.RequestDemo(Guid.NewGuid()));
        Assert.Equal("assignment.forbidden", ex.Code);
    }

    [Fact]
    public void Application_quantity_must_respect_per_worker_limits()
    {
        var listing = PublishedListing(min: 50, max: 200);

        Assert.Throws<DomainException>(() => Assignment.Apply(listing, WorkerId, 10, null));
        Assert.Throws<DomainException>(() => Assignment.Apply(listing, WorkerId, 500, null));
    }

    [Fact]
    public void Partial_acceptance_requires_a_reason()
    {
        var (_, a) = ShippedAssignment(100);

        var ex = Assert.Throws<DomainException>(() => a.Review(FirmId, 90, null));
        Assert.Equal("assignment.reason_required", ex.Code);

        a.Review(FirmId, 90, "10 adette ilmek kaçığı var");
        Assert.Equal(AssignmentStatus.Accepted, a.Status);
        Assert.Equal(10, a.RejectedQuantity);
    }

    [Fact]
    public void Zero_acceptance_rejects_and_worker_can_dispute()
    {
        var (_, a) = ShippedAssignment(100);

        a.Review(FirmId, 0, "Ölçüler demodan farklı");
        Assert.Equal(AssignmentStatus.Rejected, a.Status);

        a.OpenDispute(WorkerId, "Ölçüler demoyla aynı, fotoğraflar ekte");
        Assert.Equal(AssignmentStatus.Disputed, a.Status);

        a.ResolveDispute(workerWins: true, "Fotoğraflar işçiyi doğruluyor");
        Assert.Equal(AssignmentStatus.Accepted, a.Status);
        Assert.Equal(100, a.AcceptedQuantity);
    }

    [Fact]
    public void Auto_accept_only_after_acceptance_window()
    {
        var (_, a) = ShippedAssignment(100);
        var shippedAt = a.ShippedAt!.Value;

        Assert.Throws<DomainException>(() => a.AutoAccept(shippedAt.AddDays(2)));

        a.AutoAccept(shippedAt.AddDays(6));
        Assert.Equal(AssignmentStatus.Accepted, a.Status);
        Assert.Equal(100, a.AcceptedQuantity);
    }

    [Fact]
    public void Contract_signed_is_idempotent()
    {
        var listing = PublishedListing();
        var a = Assignment.Apply(listing, WorkerId, 100, null);
        a.RequestDemo(FirmId);
        a.SubmitDemo(WorkerId, "foto", DateTime.UtcNow);
        a.ApproveDemo(FirmId);
        a.AssignQuantity(FirmId, listing, 100);
        var contractId = Guid.NewGuid();

        Assert.True(a.MarkContractSigned(contractId));
        Assert.False(a.MarkContractSigned(contractId));
        Assert.Equal(AssignmentStatus.ContractSigned, a.Status);
    }

    [Fact]
    public void Application_stage_is_never_marked_late()
    {
        var listing = PublishedListing();
        var a = Assignment.Apply(listing, WorkerId, 100, null);

        Assert.False(a.IsLate(Today.AddDays(60))); // başvuru aşamasında gecikme sayılmaz
    }
}
