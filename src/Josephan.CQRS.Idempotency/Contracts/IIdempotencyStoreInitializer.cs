namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Implemented by stores that must prepare their storage, for example by creating a table, before they are used.
/// </summary>
/// <remarks>
/// If the registered <see cref="IIdempotencyStore"/> implements this interface, <see cref="InitializeAsync"/> is called
/// while the host starts, before it accepts requests, so the first request does not pay for it. If it throws, the host
/// fails to start. A store should still prepare itself on first use, so that it also works without a host.
/// </remarks>
public interface IIdempotencyStoreInitializer
{
    /// <summary>
    /// Prepares the storage. It must be safe to call more than once, and from several application instances
    /// at the same time.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    ValueTask InitializeAsync(CancellationToken cancellationToken);
}
