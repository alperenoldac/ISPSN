using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ISPSN.Infrastructure.Persistence.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).IsRequired().HasMaxLength(Company.NameMaxLength);
        builder.HasIndex(c => c.Name).IsUnique();

        builder.Property(c => c.ContactPerson).IsRequired().HasMaxLength(Company.ContactPersonMaxLength);
        builder.Property(c => c.Phone).IsRequired().HasMaxLength(Company.PhoneMaxLength);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(Company.EmailMaxLength);
        builder.Property(c => c.Address).IsRequired().HasMaxLength(Company.AddressMaxLength);
        builder.Property(c => c.CreatedAt).IsRequired();
    }
}
