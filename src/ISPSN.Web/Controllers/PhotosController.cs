using ISPSN.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

// Listing photos are served only to logged-in users (D7, NFR-18).
// The URL contains only the random photo id, never the owner company.
[Authorize]
public class PhotosController : Controller
{
    private readonly ListingService _listingService;

    public PhotosController(ListingService listingService)
    {
        _listingService = listingService;
    }

    [HttpGet("/photos/{photoId:guid}")]
    public Task<IActionResult> Photo(Guid photoId, CancellationToken ct)
    {
        return GetPhotoAsync(photoId, thumbnail: false, ct);
    }

    [HttpGet("/photos/{photoId:guid}/thumb")]
    public Task<IActionResult> Thumbnail(Guid photoId, CancellationToken ct)
    {
        return GetPhotoAsync(photoId, thumbnail: true, ct);
    }

    private async Task<IActionResult> GetPhotoAsync(Guid photoId, bool thumbnail, CancellationToken ct)
    {
        var content = await _listingService.GetPhotoAsync(photoId, thumbnail, ct);
        if (content is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "private, max-age=3600";
        Response.Headers.XContentTypeOptions = "nosniff";

        // No file name: nothing about the upload or the company is sent to the browser.
        return File(content.Data, content.ContentType);
    }
}
