using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Companies;
using ISPSN.Application.Images;
using ISPSN.Application.Listings;
using ISPSN.Infrastructure.Identity;
using ISPSN.Infrastructure.Images;
using ISPSN.Infrastructure.Persistence;
using ISPSN.Infrastructure.Persistence.Repositories;
using ISPSN.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ISPSN.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<StartupDataInitializer>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();   // stateless, safe to share
        return services;
    }
}
