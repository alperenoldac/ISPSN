using ISPSN.Application.Categories;

namespace ISPSN.Web.Models.Listings;

public class CreateListingViewModel
{
    public ListingInputModel Input { get; init; } = new();

    public IReadOnlyList<CategoryTreeItem> Categories { get; init; } = [];
}
