using ISPSN.Application.Abstractions;
using ISPSN.Application.Common;
using ISPSN.Domain.Entities;
using ISPSN.Domain.Exceptions;

namespace ISPSN.Application.Categories;

/// <summary>
/// UC10: the PlatformAdmin manages the two-level category tree (FR-34, FR-35, FR-36).
/// The business rules live in <see cref="Category"/>; this service loads data, checks name
/// uniqueness among siblings and saves.
/// </summary>
public class CategoryService
{
    private const string DuplicateNameMessage = "A category with this name already exists at this level.";
    private const string NotFoundMessage = "Category not found.";

    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryTreeItem>> GetTreeAsync(CancellationToken ct = default)
    {
        var all = await _categories.GetAllAsync(ct);

        return SortForDisplay(all.Where(c => c.IsRoot))
            .Select(root => new CategoryTreeItem(
                root.Id,
                root.Name,
                root.IsSystem,
                SortForDisplay(all.Where(c => c.ParentId == root.Id))
                    .Select(sub => new SubcategoryItem(sub.Id, sub.Name, sub.IsSystem))
                    .ToList()))
            .ToList();
    }

    public async Task<CategoryDetails?> GetDetailsAsync(Guid id, CancellationToken ct = default)
    {
        var category = await _categories.GetByIdAsync(id, ct);
        if (category is null)
        {
            return null;
        }

        string? parentName = null;
        if (category.ParentId is Guid parentId)
        {
            var parent = await _categories.GetByIdAsync(parentId, ct);
            parentName = parent?.Name;
        }

        return new CategoryDetails(category.Id, category.Name, category.IsSystem, parentName);
    }

    public async Task<Guid> CreateRootAsync(string name, CancellationToken ct = default)
    {
        var root = Category.CreateRoot(name);
        if (await _categories.NameExistsAmongSiblingsAsync(null, root.NormalizedName, null, ct))
        {
            throw new DomainRuleException(DuplicateNameMessage);
        }

        // FR-35: every new root gets its system "Other" subcategory immediately.
        _categories.Add(root);
        _categories.Add(root.AddSystemOtherSubcategory());
        await _unitOfWork.SaveChangesAsync(ct);
        return root.Id;
    }

    public async Task<Guid> AddSubcategoryAsync(Guid parentId, string name, CancellationToken ct = default)
    {
        var parent = await _categories.GetByIdAsync(parentId, ct)
            ?? throw new EntityNotFoundException(NotFoundMessage);

        var sub = parent.AddSubcategory(name);
        if (await _categories.NameExistsAmongSiblingsAsync(parentId, sub.NormalizedName, null, ct))
        {
            throw new DomainRuleException(DuplicateNameMessage);
        }

        _categories.Add(sub);
        await _unitOfWork.SaveChangesAsync(ct);
        return sub.Id;
    }

    public async Task RenameAsync(Guid id, string name, CancellationToken ct = default)
    {
        var category = await _categories.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException(NotFoundMessage);

        category.Rename(name);
        if (await _categories.NameExistsAmongSiblingsAsync(category.ParentId, category.NormalizedName, category.Id, ct))
        {
            throw new DomainRuleException(DuplicateNameMessage);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    // Decision D-A: a root's own system "Other" subcategory does not count as a subcategory.
    // The root can be deleted when it has no non-system subcategories and neither the root nor its
    // system "Other" subcategory has listings; both are then deleted together.
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var category = await _categories.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException(NotFoundMessage);

        if (category.IsRoot)
        {
            var children = await _categories.GetChildrenAsync(id, ct);
            var hasSubcategories = children.Any(c => !c.IsSystem);
            var systemOther = children.FirstOrDefault(c => c.IsSystem);
            var hasListings = await _categories.HasListingsAsync(id, ct)
                || (systemOther is not null && await _categories.HasListingsAsync(systemOther.Id, ct));

            category.EnsureCanDelete(hasListings, hasSubcategories);

            if (systemOther is not null)
            {
                _categories.Remove(systemOther);
            }

            _categories.Remove(category);
            await _unitOfWork.SaveChangesAsync(ct);
            return;
        }

        category.EnsureCanDelete(await _categories.HasListingsAsync(id, ct), hasSubcategories: false);
        _categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    // Non-system entries by name (case-insensitive), system entries last.
    private static IEnumerable<Category> SortForDisplay(IEnumerable<Category> categories)
    {
        return categories
            .OrderBy(c => c.IsSystem)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase);
    }
}
