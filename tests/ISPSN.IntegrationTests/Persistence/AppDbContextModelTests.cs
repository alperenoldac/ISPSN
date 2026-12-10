using ISPSN.Domain.Entities;
using ISPSN.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ISPSN.IntegrationTests.Persistence;

// These tests only inspect the EF Core model; they never open a database connection.
public class AppDbContextModelTests
{
    [Fact]
    public void Model_matches_the_latest_migration()
    {
        using var context = CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Listing_uses_xmin_as_concurrency_token()
    {
        using var context = CreateContext();
        var rowVersion = context.Model.FindEntityType(typeof(Listing))!.FindProperty("RowVersion");

        Assert.NotNull(rowVersion);
        Assert.True(rowVersion.IsConcurrencyToken);
        Assert.Equal("xmin", rowVersion.GetColumnName());
    }

    [Fact]
    public void Enums_are_stored_as_strings()
    {
        using var context = CreateContext();
        var listing = context.Model.FindEntityType(typeof(Listing))!;

        var condition = listing.FindProperty(nameof(Listing.Condition))!;
        var allowedRequestType = listing.FindProperty(nameof(Listing.AllowedRequestType))!;

        Assert.Equal(typeof(string), condition.GetTypeMapping().Converter?.ProviderClrType);
        Assert.Equal(typeof(string), allowedRequestType.GetTypeMapping().Converter?.ProviderClrType);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=model_check_only")
            .Options;

        return new AppDbContext(options);
    }
}
