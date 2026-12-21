using ISPSN.Application.Categories;
using ISPSN.Application.Search;

namespace ISPSN.Web.Models.Search;

public class SearchViewModel
{
    public SearchInputModel Input { get; init; } = new();

    public IReadOnlyList<CategoryTreeItem> Categories { get; init; } = [];

    public IReadOnlyList<ListingSearchItem> Results { get; init; } = [];

    public int MaxResults { get; init; }
}
