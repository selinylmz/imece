using Imece.Domain.Growth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Imece.Infrastructure.Persistence;

internal sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> b)
    {
        b.ToTable("WaitlistEntries");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Property(x => x.FullName).HasMaxLength(120).IsRequired();
        b.Property(x => x.PhoneNumber).HasMaxLength(10).IsRequired();
        b.Property(x => x.City).HasMaxLength(60).IsRequired();
        b.Property(x => x.Categories).HasMaxLength(300).IsRequired();
        b.Property(x => x.KvkkVersion).HasMaxLength(30).IsRequired();
        b.Property(x => x.ConsentIp).HasMaxLength(64);
        ConfigureAttribution(b);
        b.HasIndex(x => x.PhoneNumber).IsUnique(); // aynı numara bir kez sayılır
        b.HasIndex(x => x.CreatedAt);
    }

    internal static void ConfigureAttribution<T>(EntityTypeBuilder<T> b) where T : class
    {
        b.Property<string?>("UtmSource").HasMaxLength(100);
        b.Property<string?>("UtmMedium").HasMaxLength(100);
        b.Property<string?>("UtmCampaign").HasMaxLength(100);
        b.Property<string?>("Referrer").HasMaxLength(300);
        b.HasIndex("UtmSource");
    }
}

internal sealed class FirmLeadConfiguration : IEntityTypeConfiguration<FirmLead>
{
    public void Configure(EntityTypeBuilder<FirmLead> b)
    {
        b.ToTable("FirmLeads");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.EstimatedValue);
        b.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContactName).HasMaxLength(120).IsRequired();
        b.Property(x => x.PhoneNumber).HasMaxLength(10).IsRequired();
        b.Property(x => x.City).HasMaxLength(60).IsRequired();
        b.Property(x => x.Category).HasMaxLength(60).IsRequired();
        b.Property(x => x.ProductDescription).HasMaxLength(2000).IsRequired();
        b.Property(x => x.TargetUnitPrice).HasPrecision(12, 2);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.AdminNote).HasMaxLength(1000);
        b.Property(x => x.KvkkVersion).HasMaxLength(30).IsRequired();
        b.Property(x => x.ConsentIp).HasMaxLength(64);
        WaitlistEntryConfiguration.ConfigureAttribution(b);
        b.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}

internal sealed class LandingVisitConfiguration : IEntityTypeConfiguration<LandingVisit>
{
    public void Configure(EntityTypeBuilder<LandingVisit> b)
    {
        b.ToTable("LandingVisits");
        b.HasKey(x => x.Id);
        b.Property(x => x.VisitorId).HasMaxLength(64).IsRequired();
        b.Property(x => x.Path).HasMaxLength(200).IsRequired();
        WaitlistEntryConfiguration.ConfigureAttribution(b);
        b.HasIndex(x => new { x.VisitorId, x.VisitedAt });
        b.HasIndex(x => x.VisitedAt);
    }
}
