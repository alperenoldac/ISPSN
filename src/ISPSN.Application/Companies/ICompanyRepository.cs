using ISPSN.Domain.Entities;

namespace ISPSN.Application.Companies;

public interface ICompanyRepository
{
    Task<Company?> GetByIdAsync(Guid id, CancellationToken ct);

    // Ordered by Name.
    Task<IReadOnlyList<Company>> GetAllAsync(CancellationToken ct);

    // Case-insensitive comparison of the trimmed name.
    Task<bool> NameExistsAsync(string name, CancellationToken ct);

    void Add(Company company);
}
