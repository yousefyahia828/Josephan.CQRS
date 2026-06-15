namespace Josephan.CQRS;

/// <summary>
/// Marks a pipeline behavior as applicable only to command requests in a CQRS pipeline.
/// </summary>
/// <typeparam name="TCommand">
/// The type of the command being handled. Must implement <see cref="ICommand{TResponse}"/>.
/// </typeparam>
/// <typeparam name="TResponse">
/// The type of the response produced by the command handler.
/// </typeparam>
/// <remarks>
/// This interface extends <see cref="IPipelineBehavior{TRequest, TResponse}"/> and is used to
/// define cross-cutting behaviors that should only execute in the command pipeline.
///
/// Examples of command-only behaviors include:
/// - Validation
/// - Transaction handling
/// - Auditing
/// - Domain event dispatching
///
/// Implementations of this interface are intentionally excluded from query pipelines
/// to enforce strict separation between command and query responsibilities in a CQRS design.
/// </remarks>
public interface ICommandPipelineBehavior<TCommand, TResponse>
    : IPipelineBehavior<TCommand, TResponse>, ICommandBehaviorMarker
    where TCommand : IRequest<TResponse>;


/// <summary>
/// Marker interface used to indicate that a pipeline behavior is intended for command pipelines only.
/// </summary>
/// <remarks>
/// This interface does not define any members and is used purely for classification purposes.
/// It allows CQRS infrastructure to distinguish command-specific pipeline behaviors at runtime,
/// typically during dependency injection registration or pipeline composition.
///
/// Implementing this marker implies that the behavior should not be executed in query pipelines,
/// enforcing a strict separation between command and query responsibilities.
/// </remarks>
public interface ICommandBehaviorMarker;
