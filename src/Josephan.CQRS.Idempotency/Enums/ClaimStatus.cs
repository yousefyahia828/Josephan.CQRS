namespace Josephan.CQRS.Idempotency;

/// <summary>
/// The outcome of trying to claim an idempotency key.
/// </summary>
public enum ClaimStatus
{
    /// <summary>
    /// The caller owns the key and must execute the command, then complete or release the key.
    /// </summary>
    Claimed,

    /// <summary>
    /// Another caller owns the key and is still executing the command.
    /// </summary>
    InProgress,

    /// <summary>
    /// The command already ran. The stored response is returned instead of running it again.
    /// </summary>
    Completed,

    /// <summary>
    /// The key exists but was claimed with a different payload, which means the key was reused for a different request.
    /// </summary>
    Mismatch
}
