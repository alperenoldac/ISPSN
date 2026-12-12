using ISPSN.Application.Abstractions;
using ISPSN.Application.Common;
using ISPSN.Application.Security;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Application.Companies;

/// <summary>
/// UC1: the PlatformAdmin registers member companies and their users (FR-01, FR-02).
/// Field rules live in <see cref="Company"/>; this service checks name uniqueness and the user role, and saves.
/// </summary>
public class CompanyService
{
    private readonly ICompanyRepository _companies;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public CompanyService(
        ICompanyRepository companies,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _companies = companies;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CompanyListItem>> GetAllAsync(CancellationToken ct = default)
    {
        var companies = await _companies.GetAllAsync(ct);
        return companies
            .Select(c => new CompanyListItem(c.Id, c.Name, c.ContactPerson, c.Phone, c.Email))
            .ToList();
    }

    public async Task<CompanyDetails?> GetDetailsAsync(Guid id, CancellationToken ct = default)
    {
        var company = await _companies.GetByIdAsync(id, ct);
        if (company is null)
        {
            return null;
        }

        var users = await _identityService.GetCompanyUsersAsync(company.Id, ct);
        return new CompanyDetails(
            company.Id,
            company.Name,
            company.ContactPerson,
            company.Phone,
            company.Email,
            company.Address,
            company.CreatedAt,
            users);
    }

    public async Task<Guid> CreateAsync(CompanyInput input, CancellationToken ct = default)
    {
        var company = Company.Create(
            input.Name,
            input.ContactPerson,
            input.Phone,
            input.Email,
            input.Address,
            _clock.UtcNow);

        if (await _companies.NameExistsAsync(company.Name, ct))
        {
            throw new DomainRuleException("A company with this name already exists.");
        }

        _companies.Add(company);
        await _unitOfWork.SaveChangesAsync(ct);
        return company.Id;
    }

    // The password is only passed on to the identity service; it is never logged or stored here.
    public async Task AddUserAsync(
        Guid companyId,
        string fullName,
        string email,
        string role,
        string initialPassword,
        CancellationToken ct = default)
    {
        if (await _companies.GetByIdAsync(companyId, ct) is null)
        {
            throw new EntityNotFoundException("Company not found.");
        }

        if (role != Roles.CompanyManager && role != Roles.Technician)
        {
            throw new DomainRuleException("A company user must be a CompanyManager or a Technician.");
        }

        var result = await _identityService.CreateCompanyUserAsync(
            new NewCompanyUser(companyId, fullName, email, role, initialPassword), ct);

        if (!result.Succeeded)
        {
            throw new DomainRuleException(string.Join(" ", result.Errors));
        }
    }
}
