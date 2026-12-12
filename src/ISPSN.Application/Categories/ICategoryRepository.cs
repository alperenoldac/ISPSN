using ISPSN.Domain.Entities;

namespace ISPSN.Application.Categories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct);

    Task<IReadOnlyList<Category>> GetChildrenAsync(Guid parentId, CancellationToken ct);

    Task<bool> NameExistsAmongSiblingsAsync(Guid? parentId, string normalizedName, Guid? excludeCategoryId, CancellationToken ct);

    // Counts ALL listings, including removed ones (IsRemoved = true), because the foreign key is RESTRICT.
    Task<bool> HasListingsAsync(Guid categoryId, CancellationToken ct);

    void Add(Category category);

    void Remove(Category category);
}
