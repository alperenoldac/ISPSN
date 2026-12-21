using ISPSN.Application.Listings;
using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ISPSN.Infrastructure.Persistence.Repositories;

public class ListingRepository : IListingRepository
{
    private readonly AppDbContext _db;

    public ListingRepository(AppDbContext db)
    {
        _db = db;
    }

    // The photo is added through the Listing.Photo navigation.
    public void Add(Listing listing)
    {
        _db.Listings.Add(listing);
    }

    // Projects directly to MyListingItem, so ImageData and ThumbnailData are never loaded.
    public async Task<IReadOnlyList<MyListingItem>> GetCompanyListingsAsync(Guid companyId, CancellationToken ct)
    {
        return await (
                from l in _db.Listings
                where l.CompanyId == companyId && !l.IsRemoved
                join sub in _db.Categories on l.CategoryId equals sub.Id
                join root in _db.Categories on sub.ParentId equals (Guid?)root.Id
                orderby l.CreatedAt descending
                select new MyListingItem(
                    l.Id,
                    l.Photo!.Id,
                    l.PartNumber,
                    l.Manufacturer,
                    root.Name + " / " + sub.Name,
                    l.Condition,
                    l.Quantity,
                    l.Quantity - l.ReservedQuantity,
                    l.AllowedRequestType,
                    l.CreatedAt))
            .ToListAsync(ct);
    }

    // Selects only the needed image column. Thumbnails are always JPEG.
    public async Task<PhotoContent?> GetPhotoAsync(Guid photoId, bool thumbnail, CancellationToken ct)
    {
        var query = _db.ListingPhotos.Where(p => p.Id == photoId);

        return thumbnail
            ? await query.Select(p => new PhotoContent(p.ThumbnailData, ListingPhoto.JpegContentType)).FirstOrDefaultAsync(ct)
            : await query.Select(p => new PhotoContent(p.ImageData, p.ContentType)).FirstOrDefaultAsync(ct);
    }
}
