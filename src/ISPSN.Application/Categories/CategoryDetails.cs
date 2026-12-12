namespace ISPSN.Application.Categories;

public sealed record CategoryDetails(Guid Id, string Name, bool IsSystem, string? ParentName);
