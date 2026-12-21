namespace ISPSN.Application.Abstractions;

/// <summary>
/// The logged-in user of the current request, implemented in Web from the authentication cookie.
/// </summary>
public interface ICurrentUser
{
    Guid UserId { get; }

    /// <summary>
    /// The user's company from the login cookie; null for PlatformAdmin.
    /// </summary>
    Guid? CompanyId { get; }
}
