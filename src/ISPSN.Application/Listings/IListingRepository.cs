using ISPSN.Domain.Entities;

namespace ISPSN.Application.Listings;

public interface IListingRepository
{
    void Add(Listing listing);

    // Active listings of one company, newest first.
    Task<IReadOnlyList<MyListingItem>> GetCompanyListingsAsync(Guid companyId, CancellationToken ct);

    Task<PhotoContent?> GetPhotoAsync(Guid photoId, bool thumbnail, CancellationToken ct);
}
