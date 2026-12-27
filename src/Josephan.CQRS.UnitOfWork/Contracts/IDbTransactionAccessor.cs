using System.Data.Common;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Gives stores access to the current database transaction, so they can write inside it.
/// </summary>
public interface IDbTransactionAccessor
{
    /// <summary>The current transaction, or <see langword="null"/> when there is none.</summary>
    DbTransaction? CurrentTransaction { get; }
}
