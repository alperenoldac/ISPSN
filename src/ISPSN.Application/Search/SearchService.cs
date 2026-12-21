using ISPSN.Application.Abstractions;
using ISPSN.Application.Categories;
using ISPSN.Application.Listings;

namespace ISPSN.Application.Search;

/// <summary>
/// UC3 search: a Technician searches the active listings of other companies (FR-07, FR-08).
/// </summary>
public class SearchService
{
    public const int MaxResults = 100;

    private readonly ICurrentUser _currentUser;
    private readonly ICategoryRepository _categories;
    private readonly IListingRepository _listings;

    public SearchService(ICurrentUser currentUser, ICategoryRepository categories, IListingRepository listings)
    {
        _currentUser = currentUser;
        _categories = categories;
        _listings = listings;
    }

    public async Task<IReadOnlyList<ListingSearchItem>> SearchAsync(
        ListingSearchCriteria criteria, CancellationToken ct = default)
    {
        var companyId = RequireCompanyId();

        IReadOnlyCollection<Guid>? categoryIds = null;
        if (criteria.CategoryId is Guid categoryId)
        {
            var category = await _categories.GetByIdAsync(categoryId, ct);
            if (category is null)
            {
                return [];
            }

            if (category.IsRoot)
            {
                // FR-07: a search by a category includes all its subcategories.
                var children = await _categories.GetChildrenAsync(category.Id, ct);
                categoryIds = [category.Id, .. children.Select(c => c.Id)];
            }
            else
            {
                categoryIds = [category.Id];
            }
        }

        var query = new ListingSearchQuery(
            companyId,
            Normalize(criteria.PartNumber),
            Normalize(criteria.Manufacturer),
            categoryIds,
            criteria.Condition,
            Normalize(criteria.Text),
            MaxResults);

        return await _listings.SearchAsync(query, ct);
    }

    public async Task<ListingDetailsItem?> GetDetailsAsync(Guid listingId, CancellationToken ct = default)
    {
        return await _listings.GetSearchableAsync(listingId, RequireCompanyId(), ct);
    }

    // Empty or whitespace means "no filter".
    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private Guid RequireCompanyId()
    {
        return _currentUser.CompanyId
            ?? throw new InvalidOperationException("The current user does not belong to a company.");
    }
}
