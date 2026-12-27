namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Identifies one idempotent operation: the command type together with its command ID.
/// </summary>
/// <remarks>
/// The same <see cref="CommandId"/> used with two different command types gives two independent keys.
/// </remarks>
/// <param name="CommandType">The full name of the command type.</param>
/// <param name="CommandId">The ID the caller assigned to the operation.</param>
public readonly record struct IdempotencyKey(string CommandType, Guid CommandId);
