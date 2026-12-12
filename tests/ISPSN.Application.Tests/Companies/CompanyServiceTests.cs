using ISPSN.Application.Abstractions;
using ISPSN.Application.Common;
using ISPSN.Application.Companies;
using ISPSN.Application.Security;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;
using NSubstitute;

namespace ISPSN.Application.Tests.Companies;

public class CompanyServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IIdentityService _identityService = Substitute.For<IIdentityService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly CompanyService _service;

    public CompanyServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        _service = new CompanyService(_repository, _identityService, _unitOfWork, _clock);
    }

    [Fact]
    public async Task Create_uses_the_clock_for_CreatedAt_adds_the_company_saves_once_and_returns_its_id()
    {
        Company? added = null;
        _repository.Add(Arg.Do<Company>(c => added = c));

        var id = await _service.CreateAsync(ValidInput());

        Assert.NotNull(added);
        Assert.Equal(added.Id, id);
        Assert.Equal(Now, added.CreatedAt);
        Assert.Equal("Demo Factory A", added.Name);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_with_an_existing_name_throws_DomainRuleException_and_never_saves()
    {
        _repository.NameExistsAsync("Demo Factory A", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.CreateAsync(ValidInput()));

        _repository.DidNotReceive().Add(Arg.Any<Company>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddUser_for_an_unknown_company_throws_EntityNotFoundException_and_never_calls_identity_service()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Company?)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.AddUserAsync(
            Guid.NewGuid(), "Manager One", "manager1@demo-a.local", Roles.CompanyManager, "Passw0rd!"));

        await _identityService.DidNotReceive()
            .CreateCompanyUserAsync(Arg.Any<NewCompanyUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddUser_with_role_PlatformAdmin_throws_DomainRuleException_and_never_calls_identity_service()
    {
        var company = ExistingCompany();

        await Assert.ThrowsAsync<DomainRuleException>(() => _service.AddUserAsync(
            company.Id, "Manager One", "manager1@demo-a.local", Roles.PlatformAdmin, "Passw0rd!"));

        await _identityService.DidNotReceive()
            .CreateCompanyUserAsync(Arg.Any<NewCompanyUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddUser_passes_company_id_full_name_email_role_and_password_to_CreateCompanyUserAsync()
    {
        var company = ExistingCompany();
        _identityService.CreateCompanyUserAsync(Arg.Any<NewCompanyUser>(), Arg.Any<CancellationToken>())
            .Returns(IdentityOperationResult.Success());

        await _service.AddUserAsync(company.Id, "Technician One", "technician1@demo-a.local", Roles.Technician, "Passw0rd!");

        await _identityService.Received(1).CreateCompanyUserAsync(
            new NewCompanyUser(company.Id, "Technician One", "technician1@demo-a.local", Roles.Technician, "Passw0rd!"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddUser_throws_DomainRuleException_containing_the_identity_error_text_when_creation_fails()
    {
        var company = ExistingCompany();
        _identityService.CreateCompanyUserAsync(Arg.Any<NewCompanyUser>(), Arg.Any<CancellationToken>())
            .Returns(new IdentityOperationResult(false, ["Email 'manager1@demo-a.local' is already taken."]));

        var ex = await Assert.ThrowsAsync<DomainRuleException>(() => _service.AddUserAsync(
            company.Id, "Manager One", "manager1@demo-a.local", Roles.CompanyManager, "Passw0rd!"));

        Assert.Contains("is already taken", ex.Message);
    }

    [Fact]
    public async Task GetDetails_of_an_unknown_company_returns_null()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Company?)null);

        var details = await _service.GetDetailsAsync(Guid.NewGuid());

        Assert.Null(details);
    }

    private static CompanyInput ValidInput()
    {
        return new CompanyInput("Demo Factory A", "Contact One", "+90 000 000 00 00", "info@demo-a.local", "Demo Industrial Zone 1");
    }

    private Company ExistingCompany()
    {
        var company = Company.Create(
            "Demo Factory A", "Contact One", "+90 000 000 00 00", "info@demo-a.local", "Demo Industrial Zone 1", Now);
        _repository.GetByIdAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        return company;
    }
}
