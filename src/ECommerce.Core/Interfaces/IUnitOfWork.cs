namespace ECommerce.Core.Interfaces;

/// <summary>Commits all pending changes atomically (a single database transaction).</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
