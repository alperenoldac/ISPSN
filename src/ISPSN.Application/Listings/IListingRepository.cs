using ISPSN.Application.Search;
using ISPSN.Domain.Entities;

namespace ISPSN.Application.Listings;

public interface IListingRepository
{
    void Add(Listing listing);

    // Active listings of one company, newest first.
    Task<IReadOnlyList<MyListingItem>> GetCompanyListingsAsync(Guid companyId, CancellationToken ct);

    Task<PhotoContent?> GetPhotoAsync(Guid photoId, bool thumbnail, CancellationToken ct);

    // Active listings of OTHER companies, newest first.
    Task<IReadOnlyList<ListingSearchItem>> SearchAsync(ListingSearchQuery query, CancellationToken ct);

    // Null when the listing is missing, removed or owned by excludeCompanyId.
    Task<ListingDetailsItem?> GetSearchableAsync(Guid listingId, Guid excludeCompanyId, CancellationToken ct);
}
