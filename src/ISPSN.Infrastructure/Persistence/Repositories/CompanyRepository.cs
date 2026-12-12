using ISPSN.Application.Companies;
using ISPSN.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ISPSN.Infrastructure.Persistence.Repositories;

public class CompanyRepository : ICompanyRepository
{
    private readonly AppDbContext _db;

    public CompanyRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Company?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Companies.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken ct)
    {
        return await _db.Companies.OrderBy(c => c.Name).ToListAsync(ct);
    }

    public async Task<bool> NameExistsAsync(string name, CancellationToken ct)
    {
        var normalized = name.Trim().ToUpper();
        return await _db.Companies.AnyAsync(c => c.Name.ToUpper() == normalized, ct);
    }

    public void Add(Company company)
    {
        _db.Companies.Add(company);
    }
}
