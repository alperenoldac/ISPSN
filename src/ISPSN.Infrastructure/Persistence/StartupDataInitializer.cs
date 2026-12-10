using ISPSN.Application.Security;
using ISPSN.Domain.Entities;
using ISPSN.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ISPSN.Infrastructure.Persistence;

/// <summary>
/// Runs once at application start-up: applies migrations, creates the roles, the system "Other"
/// categories and the first PlatformAdmin. Every step is idempotent, so running it again creates nothing new.
/// </summary>
public class StartupDataInitializer
{
    private readonly AppDbContext _db;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<StartupDataInitializer> _logger;

    public StartupDataInitializer(
        AppDbContext db,
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        ILogger<StartupDataInitializer> logger)
    {
        _db = db;
        _roleManager = roleManager;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task InitializeAsync(FirstAdminOptions firstAdmin, CancellationToken cancellationToken = default)
    {
        await _db.Database.MigrateAsync(cancellationToken);
        await EnsureRolesAsync();
        await EnsureSystemCategoriesAsync(cancellationToken);
        await EnsureFirstAdminAsync(firstAdmin);
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var roleName in Roles.All)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            ThrowIfFailed(result, $"Could not create role '{roleName}'");
        }
    }

    // Context §3.5: there is always a system "Other" root, and every root has a system "Other" subcategory.
    private async Task EnsureSystemCategoriesAsync(CancellationToken cancellationToken)
    {
        var roots = await _db.Categories
            .Where(c => c.ParentId == null)
            .ToListAsync(cancellationToken);

        if (!roots.Any(c => c.IsSystem))
        {
            var otherRoot = Category.CreateSystemOtherRoot();
            _db.Categories.Add(otherRoot);
            roots.Add(otherRoot);
        }

        var rootIdsWithSystemSubcategory = await _db.Categories
            .Where(c => c.ParentId != null && c.IsSystem)
            .Select(c => c.ParentId!.Value)
            .ToListAsync(cancellationToken);

        foreach (var root in roots.Where(r => !rootIdsWithSystemSubcategory.Contains(r.Id)))
        {
            _db.Categories.Add(root.AddSystemOtherSubcategory());
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    // FR-40: the first PlatformAdmin is created from configuration when none exists.
    private async Task EnsureFirstAdminAsync(FirstAdminOptions firstAdmin)
    {
        var admins = await _userManager.GetUsersInRoleAsync(Roles.PlatformAdmin);
        if (admins.Count > 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(firstAdmin.Email) || string.IsNullOrWhiteSpace(firstAdmin.Password))
        {
            throw new InvalidOperationException(
                "No PlatformAdmin exists and FirstAdmin:Email / FirstAdmin:Password are not configured. Set them with dotnet user-secrets in src/ISPSN.Web.");
        }

        var user = new ApplicationUser
        {
            UserName = firstAdmin.Email,
            Email = firstAdmin.Email,
            EmailConfirmed = true,
            FullName = "Platform Administrator",
            CompanyId = null,
        };

        var createResult = await _userManager.CreateAsync(user, firstAdmin.Password);
        ThrowIfFailed(createResult, "Could not create the first PlatformAdmin");

        var roleResult = await _userManager.AddToRoleAsync(user, Roles.PlatformAdmin);
        ThrowIfFailed(roleResult, "Could not add the first PlatformAdmin to its role");

        // The e-mail is deliberately not logged.
        _logger.LogInformation("First PlatformAdmin account created.");
    }

    // Identity error descriptions never contain the password, so they are safe to include in the message.
    private static void ThrowIfFailed(IdentityResult result, string message)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(" ", result.Errors.Select(e => e.Description));
        throw new InvalidOperationException($"{message}: {errors}");
    }
}
