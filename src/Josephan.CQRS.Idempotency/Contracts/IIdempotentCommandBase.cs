using Josephan.CQRS.UnitOfWork;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Shared contract of idempotent commands. Implement <see cref="IIdempotentCommand"/> or
/// <see cref="IIdempotentCommand{TResponse}"/> instead of this interface.
/// </summary>
public interface IIdempotentCommandBase : IRequiresIdempotency
{
    /// <summary>
    /// Identifies one logical operation so that retries of it can be recognized.
    /// </summary>
    /// <remarks>
    /// Generate it once per operation on the caller's side and send the same value on every retry.
    /// It must not be <see cref="Guid.Empty"/>. Together with the command type it forms the idempotency key.
    /// </remarks>
    Guid CommandId { get; }
}
