namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Implemented by stores whose <see cref="IIdempotencyStore.CompleteAsync"/> takes part in the current
/// business transaction, so the completion commits or rolls back together with it.
/// </summary>
/// <remarks>
/// <see cref="IIdempotencyStore.TryClaimAsync"/> and <see cref="IIdempotencyStore.ReleaseAsync"/> must still be
/// independent of that transaction. For stores without this interface, the behavior delays the completion
/// until the unit of work has committed.
/// </remarks>
public interface ITransactionalIdempotencyStore : IIdempotencyStore;
