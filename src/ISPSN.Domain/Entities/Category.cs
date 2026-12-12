using ISPSN.Domain.Exceptions;

namespace ISPSN.Domain.Entities;

/// <summary>
/// A spare-part category. The tree has exactly two levels: roots and their subcategories.
/// System categories ("Other") are created by the platform and cannot be renamed or deleted.
/// </summary>
public class Category
{
    public const int NameMaxLength = 100;
    public const string OtherName = "Other";

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public Guid? ParentId { get; private set; }
    public bool IsSystem { get; private set; }

    public bool IsRoot => ParentId is null;

    // Used by EF Core to materialize entities from the database (configured in a later PR).
    private Category()
    {
    }

    private Category(string name, Guid? parentId, bool isSystem)
    {
        Id = Guid.NewGuid();
        ParentId = parentId;
        IsSystem = isSystem;
        SetName(name);
    }

    public static Category CreateRoot(string name)
    {
        return new Category(name, parentId: null, isSystem: false);
    }

    public static Category CreateSystemOtherRoot()
    {
        return new Category(OtherName, parentId: null, isSystem: true);
    }

    public Category AddSubcategory(string name)
    {
        EnsureIsRoot();
        if (IsSystem)
        {
            throw new DomainRuleException("Subcategories cannot be added to a system category.");
        }

        return new Category(name, parentId: Id, isSystem: false);
    }

    public Category AddSystemOtherSubcategory()
    {
        EnsureIsRoot();
        return new Category(OtherName, parentId: Id, isSystem: true);
    }

    public void Rename(string name)
    {
        if (IsSystem)
        {
            throw new DomainRuleException("A system category cannot be renamed.");
        }

        SetName(name);
    }

    public void EnsureCanDelete(bool hasListings, bool hasSubcategories)
    {
        if (IsSystem)
        {
            throw new DomainRuleException("A system category cannot be deleted.");
        }

        if (hasListings)
        {
            throw new DomainRuleException("A category that has listings cannot be deleted.");
        }

        if (hasSubcategories)
        {
            throw new DomainRuleException("A category that has subcategories cannot be deleted.");
        }
    }

    private void EnsureIsRoot()
    {
        if (!IsRoot)
        {
            throw new DomainRuleException("Subcategories can only be added to a root category.");
        }
    }

    private void SetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainRuleException("Category name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainRuleException($"Category name must be at most {NameMaxLength} characters.");
        }

        Name = trimmed;
        NormalizedName = trimmed.ToUpperInvariant();
    }
}
