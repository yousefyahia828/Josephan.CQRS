namespace Josephan.CQRS;

/// <summary>
/// Exception thrown when a pipeline behavior is invalid or does not satisfy the required contract
/// within the CQRS pipeline system.
/// </summary>
/// <remarks>
/// This exception is used to enforce strict pipeline registration rules. It is typically thrown
/// when a behavior type:
/// <list type="bullet">
/// <item>
/// <description>Does not implement the required pipeline behavior interface.</description>
/// </item>
/// <item>
/// <description>Violates the separation between command and query pipelines.</description>
/// </item>
/// <item>
/// <description>Is incorrectly registered in the CQRS dependency injection container.</description>
/// </item>
/// </list>
///
/// This helps ensure that only valid and properly scoped pipeline behaviors are used at runtime,
/// preventing incorrect behavior execution in command/query flows.
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="InvalidPipelineBehaviorException"/> class
/// with a specified error message.
/// </remarks>
/// <param name="message">
/// The error message that describes the reason for the exception.
/// </param>
public sealed class InvalidPipelineBehaviorException(string message) : Exception(message)
{
}