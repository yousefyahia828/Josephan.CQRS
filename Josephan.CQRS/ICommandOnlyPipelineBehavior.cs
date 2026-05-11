namespace Josephan.CQRS;

/// <summary>
/// Marks a pipeline behavior as applicable only to command requests.
/// </summary>
/// <remarks>
/// Behaviors implementing this interface are excluded from query pipelines
/// and executed only for commands.
/// </remarks>
public interface ICommandOnlyPipelineBehavior;