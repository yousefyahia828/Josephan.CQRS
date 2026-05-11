namespace Josephan.CQRS;

/// <summary>
/// Exception thrown when a pipeline behavior is invalid or does not satisfy the required contract.
/// </summary>
/// <remarks>
/// This exception is typically raised when a behavior type does not implement the required marker interfaces
/// (for example <see cref="ICommandOnlyPipelineBehavior"/>) or violates CQRS pipeline registration rules.
/// </remarks>
public sealed class InvalidPipelineBehaviorException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InvalidPipelineBehaviorException"/> class
    /// with a specified error message.
    /// </summary>
    /// <param name="message">The error message that describes the cause of the exception.</param>
    public InvalidPipelineBehaviorException(string message)
        : base(message) { }
}