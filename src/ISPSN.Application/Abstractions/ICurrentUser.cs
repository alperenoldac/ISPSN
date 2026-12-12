namespace ISPSN.Application.Abstractions;

/// <summary>
/// The logged-in user of the current request, implemented in Web from the authentication cookie.
/// </summary>
public interface ICurrentUser
{
    Guid UserId { get; }
}
