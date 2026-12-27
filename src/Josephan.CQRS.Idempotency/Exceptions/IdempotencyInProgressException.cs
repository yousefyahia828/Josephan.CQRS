namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Thrown when a command with the same ID is still running. The caller can retry later with the same command ID.
/// </summary>
/// <param name="key">The idempotency key of the running command.</param>
public sealed class IdempotencyInProgressException(IdempotencyKey key)
    : IdempotencyException(key,
        $"Command '{key.CommandType}' with ID '{key.CommandId}' is already in progress.");
