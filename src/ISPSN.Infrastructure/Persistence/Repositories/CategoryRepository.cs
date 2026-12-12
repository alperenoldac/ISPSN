using ISPSN.Application.Categories;
using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ISPSN.Infrastructure.Persistence.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public CategoryRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct)
    {
        return await _db.Categories.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Category>> GetChildrenAsync(Guid parentId, CancellationToken ct)
    {
        return await _db.Categories.Where(c => c.ParentId == parentId).ToListAsync(ct);
    }

    public async Task<bool> NameExistsAmongSiblingsAsync(
        Guid? parentId, string normalizedName, Guid? excludeCategoryId, CancellationToken ct)
    {
        var query = _db.Categories.Where(c => c.ParentId == parentId && c.NormalizedName == normalizedName);
        if (excludeCategoryId is Guid excludeId)
        {
            query = query.Where(c => c.Id != excludeId);
        }

        return await query.AnyAsync(ct);
    }

    // Removed listings (IsRemoved = true) are counted too: the foreign key to Category is RESTRICT.
    public async Task<bool> HasListingsAsync(Guid categoryId, CancellationToken ct)
    {
        return await _db.Listings.AnyAsync(l => l.CategoryId == categoryId, ct);
    }

    public void Add(Category category)
    {
        _db.Categories.Add(category);
    }

    public void Remove(Category category)
    {
        _db.Categories.Remove(category);
    }
}
