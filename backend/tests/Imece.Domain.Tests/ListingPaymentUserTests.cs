using Imece.Domain.Common;
using Imece.Domain.Listings;
using Imece.Domain.Payments;
using Imece.Domain.Users;

namespace Imece.Domain.Tests;

public class ListingTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static Listing Create(int total = 100) =>
        Listing.Create(Guid.NewGuid(), "t", "d", "c", null, null, [], total, 5m, 10, total, Today.AddDays(10),
            "q", ShippingPayer.Firm, 3, Today);

    [Fact]
    public void Reserving_all_quantity_marks_listing_full_and_release_reopens_it()
    {
        var l = Create(100);
        l.Publish();

        l.Reserve(100);
        Assert.Equal(ListingStatus.Full, l.Status);

        l.Release(30);
        Assert.Equal(ListingStatus.Published, l.Status);
        Assert.Equal(30, l.RemainingQuantity);
    }

    [Fact]
    public void Cannot_over_reserve()
    {
        var l = Create(100);
        l.Publish();
        l.Reserve(80);

        Assert.Throws<DomainException>(() => l.Reserve(30));
    }

    [Fact]
    public void Deadline_must_be_in_future()
    {
        Assert.Throws<DomainException>(() =>
            Listing.Create(Guid.NewGuid(), "t", "d", "c", null, null, [], 100, 5m, 10, 100, Today,
                "q", ShippingPayer.Firm, 3, Today));
    }
}

public class PaymentTests
{
    [Fact]
    public void Firm_pays_gross_plus_commission()
    {
        var p = Payment.Hold(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 200, 18m, 0.10m, "ref");

        Assert.Equal(3600m, p.GrossAmount);
        Assert.Equal(360m, p.CommissionAmount);
        Assert.Equal(3960m, p.TotalCharged);
    }

    [Fact]
    public void Partial_settlement_splits_money_and_refunds_the_rest()
    {
        var p = Payment.Hold(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 200, 18m, 0.10m, "ref");

        p.Settle(150, DateTime.UtcNow);

        Assert.Equal(PaymentStatus.PartiallyReleased, p.Status);
        Assert.Equal(2700m, p.ReleasedToWorker);
        Assert.Equal(270m, p.ReleasedCommission);
        Assert.Equal(990m, p.RefundedToFirm);
        Assert.Equal(p.TotalCharged, p.ReleasedToWorker + p.ReleasedCommission + p.RefundedToFirm);
    }

    [Fact]
    public void Zero_acceptance_is_full_refund_and_cannot_settle_twice()
    {
        var p = Payment.Hold(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10, 3m, 0.10m, "ref");
        p.Settle(0, DateTime.UtcNow);

        Assert.Equal(PaymentStatus.Refunded, p.Status);
        Assert.Equal(p.TotalCharged, p.RefundedToFirm);
        Assert.Throws<DomainException>(() => p.Settle(0, DateTime.UtcNow));
    }
}

public class UserTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("20000000046", true)]
    [InlineData("10000000147", false)]
    [InlineData("01234567890", false)]
    [InlineData("123", false)]
    public void National_id_checksum(string value, bool expected) =>
        Assert.Equal(expected, TurkishNationalId.IsValid(value));

    [Fact]
    public void Under_18_cannot_register_as_worker()
    {
        var today = new DateOnly(2026, 12, 1);
        var ex = Assert.Throws<DomainException>(() =>
            User.RegisterWorker("5000000000", "Genç", "hash", today.AddYears(-17), null, "iban", today));
        Assert.Equal("user.underage", ex.Code);
    }

    [Fact]
    public void New_firm_requires_admin_approval()
    {
        var firm = User.RegisterFirm("5000000000", "Ad", "Firma", "1234567890", null);
        Assert.False(firm.IsApproved);
        firm.ApproveFirm();
        Assert.True(firm.IsApproved);
    }
}

public class ListingImageTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static Listing Create() =>
        Listing.Create(Guid.NewGuid(), "t", "d", "c", null, null, [], 100, 5m, 10, 100, Today.AddDays(10),
            "q", ShippingPayer.Firm, 3, Today);

    [Fact]
    public void Listing_accepts_up_to_six_distinct_images_and_keeps_their_order()
    {
        var ids = Enumerable.Range(0, Listing.MaxImages).Select(_ => Guid.NewGuid()).ToList();
        var listing = Listing.Create(Guid.NewGuid(), "t", "d", "c", null, null, ids, 100, 5m, 10, 100, Today.AddDays(10),
            "q", ShippingPayer.Firm, 3, Today);
        Assert.Equal(ids, listing.ImageIds);

        var reordered = new List<Guid> { ids[2], ids[0] };
        listing.ReplaceImages(reordered);
        Assert.Equal(reordered, listing.ImageIds); // ilki kapak
    }

    [Fact]
    public void Listing_rejects_too_many_or_duplicate_images()
    {
        var listing = Create();
        var tooMany = Enumerable.Range(0, Listing.MaxImages + 1).Select(_ => Guid.NewGuid()).ToList();
        Assert.Equal("listing.too_many_images", Assert.Throws<DomainException>(() => listing.ReplaceImages(tooMany)).Code);

        var id = Guid.NewGuid();
        Assert.Equal("listing.duplicate_image", Assert.Throws<DomainException>(() => listing.ReplaceImages([id, id])).Code);
    }

    [Fact]
    public void Images_of_a_cancelled_listing_cannot_be_changed()
    {
        var listing = Create();
        listing.Cancel();
        Assert.Throws<DomainException>(() => listing.ReplaceImages([Guid.NewGuid()]));
    }
}