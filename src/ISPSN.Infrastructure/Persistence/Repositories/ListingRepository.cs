using ISPSN.Application.Listings;
using ISPSN.Application.Search;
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

    // Projects directly to ListingSearchItem: no image bytes and no CompanyId leave the database (FR-08, NFR-02).
    public async Task<IReadOnlyList<ListingSearchItem>> SearchAsync(ListingSearchQuery query, CancellationToken ct)
    {
        var listings = SearchableListings(query.ExcludeCompanyId);

        // All values are sent as parameters; terms are lowered in C# for a case-insensitive "contains".
        if (query.PartNumber is not null)
        {
            var term = query.PartNumber.ToLowerInvariant();
            listings = listings.Where(l => l.PartNumber.ToLower().Contains(term));
        }

        if (query.Manufacturer is not null)
        {
            var term = query.Manufacturer.ToLowerInvariant();
            listings = listings.Where(l => l.Manufacturer.ToLower().Contains(term));
        }

        if (query.Text is not null)
        {
            var term = query.Text.ToLowerInvariant();
            listings = listings.Where(l => l.Description != null && l.Description.ToLower().Contains(term));
        }

        if (query.CategoryIds is not null)
        {
            var categoryIds = query.CategoryIds;
            listings = listings.Where(l => categoryIds.Contains(l.CategoryId));
        }

        if (query.Condition is not null)
        {
            var condition = query.Condition.Value;
            listings = listings.Where(l => l.Condition == condition);
        }

        return await (
                from l in listings
                join sub in _db.Categories on l.CategoryId equals sub.Id
                join root in _db.Categories on sub.ParentId equals (Guid?)root.Id
                orderby l.CreatedAt descending
                select new ListingSearchItem(
                    l.Id,
                    l.Photo!.Id,
                    l.PartNumber,
                    l.Manufacturer,
                    root.Name + " / " + sub.Name,
                    l.Condition,
                    l.Quantity - l.ReservedQuantity,
                    l.AllowedRequestType))
            .Take(query.MaxResults)
            .ToListAsync(ct);
    }

    public async Task<ListingDetailsItem?> GetSearchableAsync(Guid listingId, Guid excludeCompanyId, CancellationToken ct)
    {
        return await (
                from l in SearchableListings(excludeCompanyId)
                where l.Id == listingId
                join sub in _db.Categories on l.CategoryId equals sub.Id
                join root in _db.Categories on sub.ParentId equals (Guid?)root.Id
                select new ListingDetailsItem(
                    l.Id,
                    l.Photo!.Id,
                    l.PartNumber,
                    l.Manufacturer,
                    root.Name + " / " + sub.Name,
                    l.Condition,
                    l.Quantity - l.ReservedQuantity,
                    l.AllowedRequestType,
                    l.Description))
            .FirstOrDefaultAsync(ct);
    }

    // Active listings of other companies; a company never finds its own listings (design §2.4).
    private IQueryable<Listing> SearchableListings(Guid excludeCompanyId)
    {
        return _db.Listings.Where(l => !l.IsRemoved && l.CompanyId != excludeCompanyId);
    }
}
