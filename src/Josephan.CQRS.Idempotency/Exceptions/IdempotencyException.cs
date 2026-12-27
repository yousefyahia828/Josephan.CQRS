namespace Josephan.CQRS.Idempotency;

/// <summary>
/// The base type of the exceptions thrown by the idempotency behavior.
/// </summary>
public abstract class IdempotencyException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IdempotencyException"/> class.
    /// </summary>
    /// <param name="key">The idempotency key the exception is about.</param>
    /// <param name="message">A description of the problem.</param>
    protected IdempotencyException(IdempotencyKey key, string message)
        : base(message)
    {
        Key = key;
    }

    /// <summary>
    /// The idempotency key the exception is about.
    /// </summary>
    public IdempotencyKey Key { get; }
}
