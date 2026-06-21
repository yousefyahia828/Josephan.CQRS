namespace Josephan.CQRS;

/// <summary>
/// Represents one or more errors that occurred during notification broadcasting.
/// </summary>
/// <remarks>
/// <see cref="BroadcastFailedException"/> consolidates multiple handler failures into a single throwable
/// exception, preserving the originating handler type alongside each inner exception via
/// <see cref="TypedExceptions"/>.
/// </remarks>
public sealed class BroadcastFailedException : Exception
{
    internal BroadcastFailedException(
        string message,
        params TypedException[] typedExceptions)
    {
        Message = message;
        TypedExceptions = typedExceptions;
    }

    internal BroadcastFailedException(
        string message,
        IEnumerable<TypedException> typedExceptions)
        : this(message, [.. typedExceptions])
    {
    }

    /// <summary>Gets a message that describes the broadcast failure.</summary>
    public override string Message { get; }

    /// <summary>
    /// Gets the list of typed exceptions captured during broadcasting, each associating a handler
    /// type with the exception it threw.
    /// </summary>
    public IReadOnlyList<TypedException> TypedExceptions { get; }
}


/// <summary>
/// Associates a notification handler's <see cref="System.Type"/> with the <see cref="System.Exception"/>
/// it threw during broadcasting.
/// </summary>
public sealed class TypedException
{
    internal TypedException(Type type, Exception exception)
    {
        Type = type;
        Exception = exception;
    }

    /// <summary>Gets the <see cref="System.Type"/> of the handler that threw the exception.</summary>
    public Type Type { get; }

    /// <summary>Gets the exception thrown by the handler.</summary>
    public Exception Exception { get; }
}