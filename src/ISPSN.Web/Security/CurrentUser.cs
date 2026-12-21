using System.Security.Claims;
using ISPSN.Application.Abstractions;
using ISPSN.Application.Security;

namespace ISPSN.Web.Security;

/// <summary>
/// Reads the logged-in user's id and company id from the authentication cookie claims of the current request.
/// </summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            var principal = GetAuthenticatedPrincipal();

            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId))
            {
                throw new InvalidOperationException("No logged-in user.");
            }

            return userId;
        }
    }

    public Guid? CompanyId
    {
        get
        {
            var principal = GetAuthenticatedPrincipal();

            // PlatformAdmin accounts have no company claim.
            var value = principal.FindFirstValue(IspsnClaimTypes.CompanyId);
            if (value is null)
            {
                return null;
            }

            if (!Guid.TryParse(value, out var companyId))
            {
                throw new InvalidOperationException("Invalid company claim.");
            }

            return companyId;
        }
    }

    private ClaimsPrincipal GetAuthenticatedPrincipal()
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            throw new InvalidOperationException("No logged-in user.");
        }

        return principal;
    }
}
