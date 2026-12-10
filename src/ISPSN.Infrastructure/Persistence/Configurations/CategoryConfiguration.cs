using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ISPSN.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).IsRequired().HasMaxLength(Category.NameMaxLength);
        builder.Property(c => c.NormalizedName).IsRequired().HasMaxLength(Category.NameMaxLength);

        // IsRoot is computed from ParentId.
        builder.Ignore(c => c.IsRoot);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        // NULLS NOT DISTINCT: two root categories (ParentId = NULL) cannot share a name either.
        builder.HasIndex(c => new { c.ParentId, c.NormalizedName })
            .IsUnique()
            .AreNullsDistinct(false);
    }
}
