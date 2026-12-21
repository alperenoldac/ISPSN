using System.Security.Claims;
using ISPSN.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ISPSN.Infrastructure.Identity;

/// <summary>
/// Adds the user's company id to the claims that are written into the authentication cookie.
/// </summary>
public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>
{
    public AppClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        // The company id is read from the database at login and stored in the protected cookie;
        // it never comes from user input.
        if (user.CompanyId.HasValue)
        {
            identity.AddClaim(new Claim(IspsnClaimTypes.CompanyId, user.CompanyId.Value.ToString()));
        }

        return identity;
    }
}
