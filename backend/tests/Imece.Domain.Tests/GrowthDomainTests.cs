using Imece.Domain.Common;
using Imece.Domain.Growth;

namespace Imece.Domain.Tests;

public class GrowthDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Waitlist_keeps_first_touch_source_when_person_rejoins()
    {
        var e = WaitlistEntry.Join("Ayşe", "5321234567", "Gaziantep", ["Örgü", " Örgü ", "Paketleme"], 20, null,
            new Attribution("Facebook", "paid", "Orgu-Aralik", null), Now, null);

        Assert.Equal("Örgü,Paketleme", e.Categories);
        Assert.Equal("facebook", e.UtmSource);

        e.Update("Ayşe K.", "Gaziantep", ["El sanatı"], 10, null, Now.AddDays(1), null);

        Assert.Equal("El sanatı", e.Categories);
        Assert.Equal("facebook", e.UtmSource); // ilk geldiği kanal değişmez
    }

    [Fact]
    public void Waitlist_requires_a_category()
    {
        var ex = Assert.Throws<DomainException>(() =>
            WaitlistEntry.Join("Ayşe", "5321234567", "Bursa", [], 10, null, Attribution.Direct, Now, null));
        Assert.Equal("waitlist.no_category", ex.Code);
    }

    [Fact]
    public void Lead_estimates_value_from_quantity_and_target_price()
    {
        var lead = FirmLead.Submit("Demir Tekstil", "Mehmet", "5321234567", "İstanbul", "Örgü", "Bebek patiği",
            1000, 18m, null, null, Attribution.Direct, null);

        Assert.Equal(18000m, lead.EstimatedValue);
        Assert.Equal(LeadStatus.New, lead.Status);

        lead.ChangeStatus(LeadStatus.Matched, "3 üreticiye dağıtıldı", Now);
        Assert.Equal(LeadStatus.Matched, lead.Status);
        Assert.Equal("3 üreticiye dağıtıldı", lead.AdminNote);
    }
}
