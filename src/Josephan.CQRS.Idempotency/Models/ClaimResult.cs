namespace Josephan.CQRS.Idempotency;

/// <summary>
/// The result of <see cref="IIdempotencyStore.TryClaimAsync"/>.
/// </summary>
/// <param name="Status">The outcome of the claim.</param>
/// <param name="ClaimToken">The token of the new claim. It is only set when <paramref name="Status"/> is <see cref="ClaimStatus.Claimed"/>.</param>
/// <param name="Response">The stored response. It is only set when <paramref name="Status"/> is <see cref="ClaimStatus.Completed"/>.</param>
public sealed record ClaimResult(
    ClaimStatus Status,
    Guid ClaimToken = default,
    byte[]? Response = null);
