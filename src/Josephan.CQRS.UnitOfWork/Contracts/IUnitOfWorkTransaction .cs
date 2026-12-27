namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// A scope over a database transaction.
/// </summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Whether this scope started the transaction and must commit or roll it back.</summary>
    bool IsOwner { get; }

    /// <summary>Commits the transaction.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the commit is done.</returns>
    Task CommitAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Rolls the transaction back.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the rollback is done.</returns>
    Task RollbackAsync(
        CancellationToken cancellationToken = default);
}
