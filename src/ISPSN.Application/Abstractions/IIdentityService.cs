namespace ISPSN.Application.Abstractions;

/// <summary>
/// User account operations, implemented with ASP.NET Core Identity in Infrastructure.
/// </summary>
public interface IIdentityService
{
    Task<IReadOnlyList<CompanyUserItem>> GetCompanyUsersAsync(Guid companyId, CancellationToken ct);

    Task<IdentityOperationResult> CreateCompanyUserAsync(NewCompanyUser user, CancellationToken ct);

    Task<IdentityOperationResult> ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken ct);
}
