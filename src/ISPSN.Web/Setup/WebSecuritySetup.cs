using ISPSN.Infrastructure.Identity;
using ISPSN.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;

namespace ISPSN.Web.Setup;

public static class WebSecuritySetup
{
    public static IServiceCollection AddIspsnMvc(this IServiceCollection services)
    {
        services.AddControllersWithViews(options =>
        {
            // Every action requires a logged-in user unless it has [AllowAnonymous];
            // every POST needs a valid antiforgery token (NFR-05).
            options.Filters.Add(new AuthorizeFilter());
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });

        return services;
    }

    public static IServiceCollection AddIspsnIdentity(this IServiceCollection services)
    {
        // Password and hashing options keep the ASP.NET Core Identity defaults.
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });

        return services;
    }
}
