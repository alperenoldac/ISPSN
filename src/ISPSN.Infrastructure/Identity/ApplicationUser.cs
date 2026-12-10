using Microsoft.AspNetCore.Identity;

namespace ISPSN.Infrastructure.Identity;

/// <summary>
/// A user account. Company users belong to exactly one company; PlatformAdmin accounts have no company.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public const int FullNameMaxLength = 100;

    public required string FullName { get; set; }

    // Null only for PlatformAdmin accounts.
    public Guid? CompanyId { get; set; }
}
