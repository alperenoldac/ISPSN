namespace ISPSN.Application.Abstractions;

public sealed record CompanyUserItem(Guid Id, string FullName, string Email, string Role);

public sealed record NewCompanyUser(Guid CompanyId, string FullName, string Email, string Role, string InitialPassword);

public sealed record IdentityOperationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static IdentityOperationResult Success() => new(true, []);
}
