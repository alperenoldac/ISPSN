using System.Reflection;
using ISPSN.Application.Security;
using ISPSN.Infrastructure.Identity;
using ISPSN.Infrastructure.Persistence;
using ISPSN.Web.Controllers;
using ISPSN.Web.Setup;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ISPSN.IntegrationTests.Web;

// These tests only inspect the service configuration; they never open a database connection.
public class WebSecuritySetupTests
{
    [Fact]
    public void Identity_lockout_is_5_attempts_for_5_minutes()
    {
        using var provider = BuildIdentityProvider();
        var options = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(5), options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(options.Lockout.AllowedForNewUsers);
        Assert.True(options.User.RequireUniqueEmail);
    }

    [Fact]
    public void Application_cookie_is_https_only_and_uses_account_paths()
    {
        using var provider = BuildIdentityProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);

        Assert.Equal(new PathString("/Account/Login"), options.LoginPath);
        Assert.Equal(new PathString("/Account/AccessDenied"), options.AccessDeniedPath);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, options.Cookie.SecurePolicy);
    }

    [Fact]
    public void Mvc_has_global_authorize_and_antiforgery_filters()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIspsnMvc();
        using var provider = services.BuildServiceProvider();

        var filters = provider.GetRequiredService<IOptions<MvcOptions>>().Value.Filters;

        Assert.Contains(filters, f => f is AuthorizeFilter);
        Assert.Contains(filters, f => f is AutoValidateAntiforgeryTokenAttribute);
    }

    [Fact]
    public void Only_login_allows_anonymous_access()
    {
        var controllerTypes = typeof(AccountController).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

        var anonymousControllers = controllerTypes
            .Where(t => t.IsDefined(typeof(AllowAnonymousAttribute), inherit: true))
            .ToList();

        var anonymousActions = controllerTypes
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => m.IsDefined(typeof(AllowAnonymousAttribute), inherit: true))
            .ToList();

        Assert.Empty(anonymousControllers);
        Assert.Equal(2, anonymousActions.Count);
        Assert.All(anonymousActions, m =>
        {
            Assert.Equal(typeof(AccountController), m.DeclaringType);
            Assert.Equal(nameof(AccountController.Login), m.Name);
        });
    }

    [Fact]
    public void CategoriesController_requires_PlatformAdmin_role()
    {
        var attributes = typeof(CategoriesController).GetCustomAttributes<AuthorizeAttribute>(inherit: true);

        Assert.Contains(attributes, a => a.Roles == Roles.PlatformAdmin);
    }

    [Fact]
    public void CompaniesController_requires_PlatformAdmin_role()
    {
        var attributes = typeof(CompaniesController).GetCustomAttributes<AuthorizeAttribute>(inherit: true);

        Assert.Contains(attributes, a => a.Roles == Roles.PlatformAdmin);
    }

    [Fact]
    public void ListingsController_requires_CompanyManager_role()
    {
        var attributes = typeof(ListingsController).GetCustomAttributes<AuthorizeAttribute>(inherit: true);

        Assert.Contains(attributes, a => a.Roles == Roles.CompanyManager);
    }

    [Fact]
    public void SearchController_requires_Technician_role()
    {
        var attributes = typeof(SearchController).GetCustomAttributes<AuthorizeAttribute>(inherit: true);

        Assert.Contains(attributes, a => a.Roles == Roles.Technician);
    }

    [Fact]
    public void PhotosController_requires_a_logged_in_user()
    {
        Assert.True(typeof(PhotosController).IsDefined(typeof(AuthorizeAttribute), inherit: true));
        Assert.False(typeof(PhotosController).IsDefined(typeof(AllowAnonymousAttribute), inherit: true));
        Assert.DoesNotContain(
            typeof(PhotosController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
            m => m.IsDefined(typeof(AllowAnonymousAttribute), inherit: true));
    }

    [Fact]
    public void Identity_uses_AppClaimsPrincipalFactory()
    {
        using var provider = BuildIdentityProvider();
        using var scope = provider.CreateScope();

        var factory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();

        Assert.IsType<AppClaimsPrincipalFactory>(factory);
    }

    private static ServiceProvider BuildIdentityProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql("Host=localhost;Database=unused"));
        services.AddIspsnIdentity();
        return services.BuildServiceProvider();
    }
}
