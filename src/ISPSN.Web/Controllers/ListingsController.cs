using ISPSN.Application.Categories;
using ISPSN.Application.Images;
using ISPSN.Application.Listings;
using ISPSN.Application.Security;
using ISPSN.Domain.Exceptions;
using ISPSN.Web.Models.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

// UC2 (create part): a CompanyManager lists the company's spare parts (FR-05, FR-30–FR-32).
[Authorize(Roles = Roles.CompanyManager)]
public class ListingsController : Controller
{
    private const int MaxRequestBytes = 10 * 1024 * 1024;

    private readonly ListingService _listingService;
    private readonly CategoryService _categoryService;
    private readonly ILogger<ListingsController> _logger;

    public ListingsController(
        ListingService listingService, CategoryService categoryService, ILogger<ListingsController> logger)
    {
        _listingService = listingService;
        _categoryService = categoryService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        return View(await _listingService.GetMyListingsAsync(ct));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        return View(await ToCreateViewModelAsync(new ListingInputModel(), ct));
    }

    // The limits are larger than the 5 MB photo limit, so a too-large photo gets the clear message
    // from the image processor; larger requests are refused by the server.
    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] ListingInputModel input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(await ToCreateViewModelAsync(input, ct));
        }

        Guid id;
        try
        {
            // The uploaded file name is never read or used.
            await using var stream = input.Photo!.OpenReadStream();
            id = await _listingService.CreateAsync(
                new CreateListingInput(
                    input.CategoryId!.Value,
                    input.PartNumber,
                    input.Manufacturer,
                    input.Condition!.Value,
                    input.Quantity,
                    input.AllowedRequestType!.Value,
                    input.Description),
                stream,
                ct);
        }
        catch (ImageRejectedException ex)
        {
            ModelState.AddModelError("Input.Photo", ex.Message);
            return View(await ToCreateViewModelAsync(input, ct));
        }
        catch (DomainRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await ToCreateViewModelAsync(input, ct));
        }

        _logger.LogInformation("Listing {ListingId} created.", id);
        TempData["Success"] = "Listing created.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CreateListingViewModel> ToCreateViewModelAsync(ListingInputModel input, CancellationToken ct)
    {
        return new CreateListingViewModel
        {
            Input = input,
            Categories = await _categoryService.GetTreeAsync(ct),
        };
    }
}
