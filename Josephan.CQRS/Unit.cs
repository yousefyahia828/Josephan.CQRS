namespace Josephan.CQRS;

/// <summary>
/// Represents a void-like return type for commands and operations that do not return a value.
/// This is commonly used in CQRS pipelines to unify handlers under a single generic response model.
/// </summary>
/// <remarks>
/// Similar to <c>void</c>, but usable in generic type parameters.
/// A single instance <see cref="Value"/> is used to represent the absence of a result.
/// </remarks>
public readonly struct Unit
{
    /// <summary>
    /// Gets the singleton instance of <see cref="Unit"/>.
    /// </summary>
    public static readonly Unit Value = new();
}