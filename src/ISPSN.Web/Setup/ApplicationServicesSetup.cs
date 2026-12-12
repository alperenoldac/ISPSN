using ISPSN.Application.Categories;
using ISPSN.Application.Companies;

namespace ISPSN.Web.Setup;

public static class ApplicationServicesSetup
{
    public static IServiceCollection AddIspsnApplication(this IServiceCollection services)
    {
        services.AddScoped<CategoryService>();
        services.AddScoped<CompanyService>();
        return services;
    }
}
