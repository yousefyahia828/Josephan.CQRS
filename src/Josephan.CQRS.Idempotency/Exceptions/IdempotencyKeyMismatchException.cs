namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Thrown when a command ID was already used with a different payload.
/// </summary>
/// <param name="key">The idempotency key that was reused.</param>
public sealed class IdempotencyKeyMismatchException(IdempotencyKey key)
    : IdempotencyException(key,
        $"Command ID '{key.CommandId}' was already used with a different '{key.CommandType}' payload.");
