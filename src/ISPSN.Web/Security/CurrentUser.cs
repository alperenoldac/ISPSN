using System.Security.Claims;
using ISPSN.Application.Abstractions;

namespace ISPSN.Web.Security;

/// <summary>
/// Reads the logged-in user's id from the authentication cookie claims of the current request.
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
            var principal = _httpContextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true)
            {
                throw new InvalidOperationException("No logged-in user.");
            }

            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId))
            {
                throw new InvalidOperationException("No logged-in user.");
            }

            return userId;
        }
    }
}
