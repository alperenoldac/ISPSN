namespace ISPSN.Web.Models.Categories;

public class RenameCategoryViewModel
{
    public Guid Id { get; set; }

    public string CurrentName { get; set; } = string.Empty;

    public string? ParentName { get; set; }

    public CategoryNameInputModel Input { get; set; } = new();
}
