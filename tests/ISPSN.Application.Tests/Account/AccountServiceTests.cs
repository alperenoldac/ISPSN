using ISPSN.Application.Abstractions;
using ISPSN.Application.Account;
using ISPSN.Domain.Exceptions;
using NSubstitute;

namespace ISPSN.Application.Tests.Account;

public class AccountServiceTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly IIdentityService _identityService = Substitute.For<IIdentityService>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _currentUser.UserId.Returns(UserId);
        _service = new AccountService(_identityService, _currentUser);
    }

    [Fact]
    public async Task ChangePassword_passes_the_current_user_id_and_both_passwords_to_ChangePasswordAsync()
    {
        _identityService.ChangePasswordAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(IdentityOperationResult.Success());

        await _service.ChangePasswordAsync("OldPassw0rd!", "NewPassw0rd!");

        await _identityService.Received(1)
            .ChangePasswordAsync(UserId, "OldPassw0rd!", "NewPassw0rd!", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePassword_throws_DomainRuleException_containing_the_identity_error_text_when_the_change_fails()
    {
        _identityService.ChangePasswordAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new IdentityOperationResult(false, ["Incorrect password."]));

        var ex = await Assert.ThrowsAsync<DomainRuleException>(
            () => _service.ChangePasswordAsync("WrongPassw0rd!", "NewPassw0rd!"));

        Assert.Contains("Incorrect password.", ex.Message);
    }
}
