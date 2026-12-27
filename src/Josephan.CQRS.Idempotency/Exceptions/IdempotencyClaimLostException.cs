namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Thrown when a command finished but no longer holds its key, usually because its lease expired and another
/// caller took over. Throwing rolls the business transaction back, so the command is not applied twice.
/// </summary>
/// <param name="key">The idempotency key whose claim was lost.</param>
public sealed class IdempotencyClaimLostException(IdempotencyKey key)
    : IdempotencyException(key,
        $"The claim on command '{key.CommandType}' with ID '{key.CommandId}' was lost before it completed.");
