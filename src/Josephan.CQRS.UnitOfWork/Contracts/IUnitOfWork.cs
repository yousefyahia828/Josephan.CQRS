namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Starts or joins a database transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Starts a transaction, or joins the current one.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The scope. <see cref="IUnitOfWorkTransaction.IsOwner"/> is true only for the one that started it.</returns>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);
}
