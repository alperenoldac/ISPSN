using ISPSN.Application.Abstractions;
using ISPSN.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ISPSN.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public IdentityService(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<IReadOnlyList<CompanyUserItem>> GetCompanyUsersAsync(Guid companyId, CancellationToken ct)
    {
        return await (
                from user in _db.Users
                join userRole in _db.UserRoles on user.Id equals userRole.UserId
                join role in _db.Roles on userRole.RoleId equals role.Id
                where user.CompanyId == companyId
                orderby user.FullName
                select new CompanyUserItem(user.Id, user.FullName, user.Email ?? string.Empty, role.Name ?? string.Empty))
            .ToListAsync(ct);
    }

    // Identity error descriptions never contain the password, so they are safe to return.
    public async Task<IdentityOperationResult> CreateCompanyUserAsync(NewCompanyUser user, CancellationToken ct)
    {
        var appUser = new ApplicationUser
        {
            UserName = user.Email,
            Email = user.Email,
            EmailConfirmed = true,
            FullName = user.FullName.Trim(),
            CompanyId = user.CompanyId,
        };

        var createResult = await _userManager.CreateAsync(appUser, user.InitialPassword);
        if (!createResult.Succeeded)
        {
            return ToFailure(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(appUser, user.Role);
        if (!roleResult.Succeeded)
        {
            // A user without a role must not remain in the database.
            await _userManager.DeleteAsync(appUser);
            return ToFailure(roleResult);
        }

        return IdentityOperationResult.Success();
    }

    private static IdentityOperationResult ToFailure(IdentityResult result)
    {
        return new IdentityOperationResult(false, result.Errors.Select(e => e.Description).ToList());
    }
}
