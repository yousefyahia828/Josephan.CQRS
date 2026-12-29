namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Gives an idempotent command a stable name for its idempotency key, so the class can be renamed or moved.
/// </summary>
/// <remarks>
/// Without this attribute the full type name is used. When renaming a command that is already in use,
/// set the name to its old full type name.
/// </remarks>
/// <param name="name">A unique name of at most 400 characters.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class IdempotencyNameAttribute(string name) : Attribute
{
    /// <summary>The name stored in the idempotency key.</summary>
    public string Name { get; } = name;
}
