using ISPSN.Application.Categories;
using ISPSN.Application.Common;
using ISPSN.Application.Security;
using ISPSN.Domain.Exceptions;
using ISPSN.Web.Models.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

// UC10: only the PlatformAdmin manages the category tree (FR-34, FR-35, FR-36).
[Authorize(Roles = Roles.PlatformAdmin)]
public class CategoriesController : Controller
{
    private readonly CategoryService _categoryService;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(CategoryService categoryService, ILogger<CategoriesController> logger)
    {
        _categoryService = categoryService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = new CategoryIndexViewModel { Roots = await _categoryService.GetTreeAsync(ct) };
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoot(CategoryNameInputModel input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var id = await _categoryService.CreateRootAsync(input.Name, ct);
            _logger.LogInformation("Category {CategoryId} created.", id);
            TempData["Success"] = "Category created.";
        }
        catch (DomainRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AddSubcategory(Guid parentId, CategoryNameInputModel input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var id = await _categoryService.AddSubcategoryAsync(parentId, input.Name, ct);
            _logger.LogInformation("Category {CategoryId} created.", id);
            TempData["Success"] = "Subcategory added.";
        }
        catch (DomainRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Rename(Guid id, CancellationToken ct)
    {
        var details = await _categoryService.GetDetailsAsync(id, ct);
        if (details is null || details.IsSystem)
        {
            return NotFound();
        }

        return View(ToRenameViewModel(details, new CategoryNameInputModel { Name = details.Name }));
    }

    [HttpPost]
    public async Task<IActionResult> Rename(Guid id, [Bind(Prefix = "Input")] CategoryNameInputModel input, CancellationToken ct)
    {
        // Loaded to show the current name again when the form is returned with errors.
        var details = await _categoryService.GetDetailsAsync(id, ct);
        if (details is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(ToRenameViewModel(details, input));
        }

        try
        {
            await _categoryService.RenameAsync(id, input.Name, ct);
        }
        catch (DomainRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(ToRenameViewModel(details, input));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        _logger.LogInformation("Category {CategoryId} renamed.", id);
        TempData["Success"] = "Category renamed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _categoryService.DeleteAsync(id, ct);
            _logger.LogInformation("Category {CategoryId} deleted.", id);
            TempData["Success"] = "Category deleted.";
        }
        catch (DomainRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    private string? FirstModelError()
    {
        return ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault();
    }

    private static RenameCategoryViewModel ToRenameViewModel(CategoryDetails details, CategoryNameInputModel input)
    {
        return new RenameCategoryViewModel
        {
            Id = details.Id,
            CurrentName = details.Name,
            ParentName = details.ParentName,
            Input = input,
        };
    }
}
