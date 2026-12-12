using ISPSN.Application.Categories;

namespace ISPSN.Web.Setup;

public static class ApplicationServicesSetup
{
    public static IServiceCollection AddIspsnApplication(this IServiceCollection services)
    {
        services.AddScoped<CategoryService>();
        return services;
    }
}
