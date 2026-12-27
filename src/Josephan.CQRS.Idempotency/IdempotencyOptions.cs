namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Options that control how long idempotency keys live.
/// </summary>
public sealed class IdempotencyOptions
{
    /// <summary>
    /// How long a completed command and its response are remembered. Retries inside this window receive the stored response.
    /// Defaults to 24 hours.
    /// </summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// How long a running command holds its key. It must be clearly longer than your slowest command: if the lease expires
    /// while the command is still running, a retry can start the command a second time. Defaults to 1 minute.
    /// </summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How often the store removes expired keys. It only affects how much storage is used, because expired keys
    /// are ignored when claiming. Stores that expire keys on their own may ignore it. Defaults to 5 minutes.
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Whether to check when the host starts that the idempotency behavior is registered. If a command implements
    /// <see cref="IIdempotentCommand"/> but <c>AddIdempotencyBehavior()</c> was not called, startup fails instead of
    /// letting the command run on every call. The check needs a host and is skipped without one. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ValidateRegistration { get; set; } = true;
}
