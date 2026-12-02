using Imece.Domain.Assignments;
using Imece.Domain.Listings;
using Imece.Domain.Payments;
using Imece.Domain.Ratings;
using Imece.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Imece.Infrastructure.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.DisplayName);
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.PhoneNumber).HasMaxLength(10).IsRequired();
        b.Property(x => x.FullName).HasMaxLength(120).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        b.Property(x => x.City).HasMaxLength(60);
        b.Property(x => x.NationalIdHash).HasMaxLength(100);
        b.Property(x => x.EncryptedIban).HasMaxLength(500);
        b.Property(x => x.CompanyName).HasMaxLength(200);
        b.Property(x => x.TaxNumber).HasMaxLength(10);
        b.HasIndex(x => x.PhoneNumber).IsUnique();
        b.HasIndex(x => x.NationalIdHash).IsUnique().HasFilter("national_id_hash IS NOT NULL");
    }
}

internal sealed class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> b)
    {
        b.ToTable("Listings");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.RemainingQuantity);
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        b.Property(x => x.Category).HasMaxLength(60).IsRequired();
        b.Property(x => x.City).HasMaxLength(60);
        b.Property(x => x.RecipeUrl).HasMaxLength(500);
        b.PrimitiveCollection(x => x.ImageIds).HasColumnType("uuid[]").IsRequired(); // PostgreSQL dizisi; sıra = görsel sırası
        b.Property(x => x.QualityCriteria).HasMaxLength(2000).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.ShippingPayer).HasConversion<string>().HasMaxLength(20);
        // Optimistic concurrency (PostgreSQL xmin): iki eşzamanlı atama ilanın adedini aşamaz.
        b.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.FirmId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.Status, x.Deadline });
    }
}

internal sealed class StoredFileConfiguration : IEntityTypeConfiguration<Imece.Domain.Files.StoredFile>
{
    public void Configure(EntityTypeBuilder<Imece.Domain.Files.StoredFile> b)
    {
        b.ToTable("StoredFiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        b.Property(x => x.Credit).HasMaxLength(300);
        b.Property(x => x.SourceUrl).HasMaxLength(500);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.OwnerId, x.CreatedAt });
        // Temizlik işi: sahipsiz ve eski dosyalar
        b.HasIndex(x => x.CreatedAt).HasFilter("attached_at IS NULL");
    }
}

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> b)
    {
        b.ToTable("Assignments");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.RejectedQuantity);
        b.Ignore(x => x.GrossAmount);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Property(x => x.WorkerNote).HasMaxLength(1000);
        b.Property(x => x.DemoReference).HasMaxLength(500);
        b.Property(x => x.MaterialTrackingCode).HasMaxLength(60);
        b.Property(x => x.ProductTrackingCode).HasMaxLength(60);
        b.Property(x => x.ReviewNote).HasMaxLength(1000);
        b.Property(x => x.DisputeReason).HasMaxLength(1000);
        b.Property(x => x.ResolutionNote).HasMaxLength(1000);
        b.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        b.HasOne<Listing>().WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.WorkerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.FirmId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ListingId);
        b.HasIndex(x => new { x.WorkerId, x.Status });
        b.HasIndex(x => x.Status);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("Payments");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.ProviderReference).HasMaxLength(100).IsRequired();
        foreach (var p in new[] { nameof(Payment.UnitPrice), nameof(Payment.GrossAmount), nameof(Payment.CommissionAmount),
                     nameof(Payment.TotalCharged), nameof(Payment.ReleasedToWorker), nameof(Payment.ReleasedCommission),
                     nameof(Payment.RefundedToFirm) })
            b.Property<decimal>(p).HasPrecision(14, 2);
        b.Property(x => x.CommissionRate).HasPrecision(5, 4);
        b.HasOne<Assignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.AssignmentId).IsUnique();
    }
}

internal sealed class RatingConfiguration : IEntityTypeConfiguration<Rating>
{
    public void Configure(EntityTypeBuilder<Rating> b)
    {
        b.ToTable("Ratings");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.HasOne<Assignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.AssignmentId, x.FromUserId }).IsUnique();
        b.HasIndex(x => x.ToUserId);
        b.ToTable(t => t.HasCheckConstraint("ck_ratings_score", "score BETWEEN 1 AND 5"));
    }
}
