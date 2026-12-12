namespace ISPSN.Application.Abstractions;

/// <summary>
/// Saves all changes made through the repositories in one transaction.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
