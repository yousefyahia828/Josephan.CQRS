namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Implemented by stores that must be cleaned up periodically because they do not forget expired keys on their own.
/// </summary>
/// <remarks>
/// If the registered <see cref="IIdempotencyStore"/> implements this interface, the cleanup service calls
/// <see cref="RemoveExpiredAsync"/> every <see cref="IdempotencyOptions.CleanupInterval"/>. Stores that expire keys
/// natively (for example through a time-to-live) do not need to implement it.
/// </remarks>
public interface IExpiredKeyRemover
{
    /// <summary>
    /// Removes the keys whose lease or retention has passed.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The number of keys that were removed.</returns>
    ValueTask<int> RemoveExpiredAsync(CancellationToken cancellationToken);
}
