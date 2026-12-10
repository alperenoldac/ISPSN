using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ISPSN.Infrastructure.Persistence.Configurations;

public class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    private const int EnumMaxLength = 20;

    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.ToTable("Listings", t => t.HasCheckConstraint(
            "CK_Listings_ReservedQuantity",
            "\"ReservedQuantity\" >= 0 AND \"ReservedQuantity\" <= \"Quantity\""));

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(l => l.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(l => l.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.PartNumber).IsRequired().HasMaxLength(Listing.PartNumberMaxLength);
        builder.Property(l => l.Manufacturer).IsRequired().HasMaxLength(Listing.ManufacturerMaxLength);
        builder.Property(l => l.Description).HasMaxLength(Listing.DescriptionMaxLength);

        builder.Property(l => l.Condition).HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(l => l.AllowedRequestType).HasConversion<string>().HasMaxLength(EnumMaxLength);

        // AvailableQuantity is computed from Quantity and ReservedQuantity.
        builder.Ignore(l => l.AvailableQuantity);

        builder.HasIndex(l => l.CategoryId);
        builder.HasIndex(l => l.PartNumber);
        builder.HasIndex(l => l.Manufacturer);

        // Optimistic concurrency: Npgsql maps a uint row version to the PostgreSQL
        // system column xmin, so no real column is created.
        builder.Property<uint>("RowVersion").IsRowVersion();

        // The only Cascade in the model. It lets EF delete the old photo row when
        // Listing.ReplacePhoto or Listing.Remove detaches it (FR-33).
        // Listings themselves are only soft-deleted.
        builder.HasOne(l => l.Photo)
            .WithOne()
            .HasForeignKey<ListingPhoto>(p => p.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
