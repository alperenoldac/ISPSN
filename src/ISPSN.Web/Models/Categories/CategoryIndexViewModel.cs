using ISPSN.Application.Categories;

namespace ISPSN.Web.Models.Categories;

public class CategoryIndexViewModel
{
    public IReadOnlyList<CategoryTreeItem> Roots { get; set; } = [];
}
