using ISPSN.Application.Abstractions;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Application.Account;

/// <summary>
/// UC11: a logged-in user changes their own password (FR-37).
/// Identity checks the current password and the password rules; the passwords are never logged.
/// </summary>
public class AccountService
{
    private readonly IIdentityService _identityService;
    private readonly ICurrentUser _currentUser;

    public AccountService(IIdentityService identityService, ICurrentUser currentUser)
    {
        _identityService = identityService;
        _currentUser = currentUser;
    }

    public async Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var result = await _identityService.ChangePasswordAsync(_currentUser.UserId, currentPassword, newPassword, ct);
        if (!result.Succeeded)
        {
            throw new DomainRuleException(string.Join(" ", result.Errors));
        }
    }
}
