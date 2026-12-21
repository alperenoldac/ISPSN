using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Images;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Application.Listings;

/// <summary>
/// UC2 create part: a CompanyManager creates a listing with a photo (FR-05, FR-30, FR-31, FR-32).
/// The business rules live in <see cref="Listing"/> and <see cref="ListingPhoto"/>.
/// </summary>
public class ListingService
{
    private readonly ICurrentUser _currentUser;
    private readonly ICategoryRepository _categories;
    private readonly IListingRepository _listings;
    private readonly IImageProcessor _imageProcessor;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public ListingService(
        ICurrentUser currentUser,
        ICategoryRepository categories,
        IListingRepository listings,
        IImageProcessor imageProcessor,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _currentUser = currentUser;
        _categories = categories;
        _listings = listings;
        _imageProcessor = imageProcessor;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<IReadOnlyList<MyListingItem>> GetMyListingsAsync(CancellationToken ct = default)
    {
        return await _listings.GetCompanyListingsAsync(RequireCompanyId(), ct);
    }

    public async Task<Guid> CreateAsync(CreateListingInput input, Stream photo, CancellationToken ct = default)
    {
        var companyId = RequireCompanyId();

        // The category is checked before the photo is processed (cheap check first).
        // Root categories are rejected by Listing.Create.
        var category = await _categories.GetByIdAsync(input.CategoryId, ct)
            ?? throw new DomainRuleException("Select a valid subcategory.");

        // ImageRejectedException is not caught here; the controller shows its message.
        var processed = await _imageProcessor.ProcessAsync(photo, ct);

        var now = _clock.UtcNow;
        var listingPhoto = ListingPhoto.Create(processed.ContentType, processed.ImageData, processed.ThumbnailData, now);
        var listing = Listing.Create(
            companyId,
            category,
            input.PartNumber,
            input.Manufacturer,
            input.Condition,
            input.Quantity,
            input.AllowedRequestType,
            input.Description,
            listingPhoto,
            now);

        // The listing and its photo are saved in one transaction.
        _listings.Add(listing);
        await _unitOfWork.SaveChangesAsync(ct);
        return listing.Id;
    }

    // Every logged-in user may see the photo of an active listing (search shows thumbnails);
    // the photo id is random and not linked to the company in the URL (D7).
    public async Task<PhotoContent?> GetPhotoAsync(Guid photoId, bool thumbnail, CancellationToken ct = default)
    {
        return await _listings.GetPhotoAsync(photoId, thumbnail, ct);
    }

    private Guid RequireCompanyId()
    {
        return _currentUser.CompanyId
            ?? throw new InvalidOperationException("The current user does not belong to a company.");
    }
}
