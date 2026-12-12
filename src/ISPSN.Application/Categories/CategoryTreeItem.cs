namespace ISPSN.Application.Categories;

public sealed record CategoryTreeItem(Guid Id, string Name, bool IsSystem, IReadOnlyList<SubcategoryItem> Subcategories);

public sealed record SubcategoryItem(Guid Id, string Name, bool IsSystem);
