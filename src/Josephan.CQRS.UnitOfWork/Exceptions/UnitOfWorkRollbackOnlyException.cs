namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// The transaction was rolled back because a command that joined it failed.
/// </summary>
public sealed class UnitOfWorkRollbackOnlyException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="innerException">The failure of the nested command.</param>
    public UnitOfWorkRollbackOnlyException(Exception innerException)
        : base("A nested command failed, so the unit of work cannot be committed.", innerException)
    {
    }
}
