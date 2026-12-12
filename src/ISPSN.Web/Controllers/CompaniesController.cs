using ISPSN.Application.Common;
using ISPSN.Application.Companies;
using ISPSN.Application.Security;
using ISPSN.Domain.Exceptions;
using ISPSN.Web.Models.Companies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

// UC1: only the PlatformAdmin registers member companies and their users (FR-01, FR-02).
[Authorize(Roles = Roles.PlatformAdmin)]
public class CompaniesController : Controller
{
    private readonly CompanyService _companyService;
    private readonly ILogger<CompaniesController> _logger;

    public CompaniesController(CompanyService companyService, ILogger<CompaniesController> logger)
    {
        _companyService = companyService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        return View(await _companyService.GetAllAsync(ct));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CompanyInputModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CompanyInputModel input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        Guid id;
        try
        {
            id = await _companyService.CreateAsync(
                new CompanyInput(input.Name, input.ContactPerson, input.Phone, input.Email, input.Address), ct);
        }
        catch (DomainRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(input);
        }

        _logger.LogInformation("Company {CompanyId} registered.", id);
        TempData["Success"] = "Company registered.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var details = await _companyService.GetDetailsAsync(id, ct);
        if (details is null)
        {
            return NotFound();
        }

        return View(details);
    }

    // id is the company id.
    [HttpGet]
    public async Task<IActionResult> AddUser(Guid id, CancellationToken ct)
    {
        var company = await _companyService.GetDetailsAsync(id, ct);
        if (company is null)
        {
            return NotFound();
        }

        return View(ToAddUserViewModel(company, new NewUserInputModel()));
    }

    [HttpPost]
    public async Task<IActionResult> AddUser(Guid id, [Bind(Prefix = "Input")] NewUserInputModel input, CancellationToken ct)
    {
        // Loaded to show the company name again when the form is returned with errors.
        var company = await _companyService.GetDetailsAsync(id, ct);
        if (company is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return ViewWithoutPasswords(company, input);
        }

        try
        {
            await _companyService.AddUserAsync(id, input.FullName, input.Email, input.Role, input.InitialPassword, ct);
        }
        catch (DomainRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return ViewWithoutPasswords(company, input);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        // The e-mail and the password are deliberately not logged.
        _logger.LogInformation("User created for company {CompanyId} with role {Role}.", id, input.Role);
        TempData["Success"] = "User created.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // The password is never sent back to the browser after a failed POST.
    private IActionResult ViewWithoutPasswords(CompanyDetails company, NewUserInputModel input)
    {
        input.InitialPassword = string.Empty;
        input.ConfirmPassword = string.Empty;
        return View(ToAddUserViewModel(company, input));
    }

    private static AddUserViewModel ToAddUserViewModel(CompanyDetails company, NewUserInputModel input)
    {
        return new AddUserViewModel
        {
            CompanyId = company.Id,
            CompanyName = company.Name,
            Input = input,
        };
    }
}
