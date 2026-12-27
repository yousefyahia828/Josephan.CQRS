namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Stores idempotency keys and the responses of completed commands.
/// </summary>
/// <remarks>
/// <see cref="TryClaimAsync"/> must be atomic: when many callers claim the same key at the same time,
/// exactly one of them receives <see cref="ClaimStatus.Claimed"/>.
/// <para>
/// A claimed key expires after its lease, so a caller that crashed cannot block the key forever.
/// A completed key expires after its retention. An expired key behaves as if it never existed.
/// </para>
/// <para>
/// Every claim gets a new token. <see cref="CompleteAsync"/> and <see cref="ReleaseAsync"/> only act when the
/// token matches the current claim and the key is still in progress; otherwise they do nothing. This stops a slow
/// caller whose lease expired from overwriting the result of the caller that took over.
/// </para>
/// To verify an implementation, inherit <c>IdempotencyStoreContractTests</c> from the
/// <c>Josephan.CQRS.Idempotency.Testing</c> project.
/// </remarks>
public interface IIdempotencyStore
{
    /// <summary>
    /// Tries to claim <paramref name="key"/> for the caller.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="fingerprint">A hash of the command payload, used to detect the same key being reused with different data.</param>
    /// <param name="lease">How long the claim lasts if the caller neither completes nor releases it.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see cref="ClaimStatus.Claimed"/> with a new claim token when there is no live entry for the key;
    /// <see cref="ClaimStatus.Mismatch"/> when a live entry has a different fingerprint;
    /// <see cref="ClaimStatus.InProgress"/> when another caller is still executing;
    /// <see cref="ClaimStatus.Completed"/> with the stored response when an earlier execution finished.
    /// </returns>
    ValueTask<ClaimResult> TryClaimAsync(
        IdempotencyKey key,
        string fingerprint,
        TimeSpan lease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Stores the response of a claimed key and marks it completed.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="claimToken">The token returned by the claim. A different token is ignored.</param>
    /// <param name="response">The serialized response to replay for retries.</param>
    /// <param name="retention">How long the completed key and its response are kept.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true"/> when the key was completed; <see langword="false"/> when the claim is no longer held.</returns>
    ValueTask<bool> CompleteAsync(
        IdempotencyKey key,
        Guid claimToken,
        byte[] response,
        TimeSpan retention,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gives up a claimed key so that a retry can execute the command again.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="claimToken">The token returned by the claim. A different token is ignored.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    ValueTask ReleaseAsync(
        IdempotencyKey key,
        Guid claimToken,
        CancellationToken cancellationToken);
}
