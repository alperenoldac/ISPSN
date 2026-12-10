using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ISPSN.Infrastructure.Persistence.Configurations;

public class ListingPhotoConfiguration : IEntityTypeConfiguration<ListingPhoto>
{
    // The domain has no constant for this; "image/jpeg" and "image/png" both fit.
    private const int ContentTypeMaxLength = 20;

    public void Configure(EntityTypeBuilder<ListingPhoto> builder)
    {
        builder.ToTable("ListingPhotos");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(ContentTypeMaxLength);
        builder.Property(p => p.ImageData).IsRequired();
        builder.Property(p => p.ThumbnailData).IsRequired();
        builder.Property(p => p.UploadedAt).IsRequired();
    }
}
