using ISPSN.Application.Categories;
using ISPSN.Application.Search;
using ISPSN.Application.Security;
using ISPSN.Web.Models.Search;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

// UC3 (search parts): a Technician searches other companies' listings (FR-07, FR-08).
[Authorize(Roles = Roles.Technician)]
public class SearchController : Controller
{
    private readonly SearchService _searchService;
    private readonly CategoryService _categoryService;

    public SearchController(SearchService searchService, CategoryService categoryService)
    {
        _searchService = searchService;
        _categoryService = categoryService;
    }

    // Search changes no data, so it is a GET form (bookmarkable; no antiforgery needed,
    // NFR-05 covers state-changing requests).
    [HttpGet]
    public async Task<IActionResult> Index([Bind(Prefix = "Input")] SearchInputModel input, CancellationToken ct)
    {
        IReadOnlyList<ListingSearchItem> results = [];
        if (ModelState.IsValid)
        {
            results = await _searchService.SearchAsync(
                new ListingSearchCriteria(
                    input.PartNumber, input.Manufacturer, input.CategoryId, input.Condition, input.Text),
                ct);
        }

        return View(new SearchViewModel
        {
            Input = input,
            Categories = await _categoryService.GetTreeAsync(ct),
            Results = results,
            MaxResults = SearchService.MaxResults,
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var item = await _searchService.GetDetailsAsync(id, ct);
        if (item is null)
        {
            return NotFound();
        }

        return View(item);
    }
}
