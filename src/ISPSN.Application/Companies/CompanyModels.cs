using ISPSN.Application.Abstractions;

namespace ISPSN.Application.Companies;

public sealed record CompanyInput(string Name, string ContactPerson, string Phone, string Email, string Address);

public sealed record CompanyListItem(Guid Id, string Name, string ContactPerson, string Phone, string Email);

public sealed record CompanyDetails(
    Guid Id,
    string Name,
    string ContactPerson,
    string Phone,
    string Email,
    string Address,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CompanyUserItem> Users);
