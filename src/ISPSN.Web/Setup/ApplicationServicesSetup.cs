using ISPSN.Application.Abstractions;
using ISPSN.Application.Account;
using ISPSN.Application.Categories;
using ISPSN.Application.Companies;
using ISPSN.Application.Listings;
using ISPSN.Application.Search;
using ISPSN.Web.Security;

namespace ISPSN.Web.Setup;

public static class ApplicationServicesSetup
{
    public static IServiceCollection AddIspsnApplication(this IServiceCollection services)
    {
        services.AddScoped<CategoryService>();
        services.AddScoped<CompanyService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<AccountService>();
        services.AddScoped<ListingService>();
        services.AddScoped<SearchService>();
        return services;
    }
}
