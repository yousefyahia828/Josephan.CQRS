namespace Josephan.CQRS;

/// <summary>
/// Represents a pipeline behavior that is executed only for query requests.
/// </summary>
/// <typeparam name="TQuery">
/// The type of the query being handled. Must implement <see cref="IQuery{TResponse}"/>.
/// </typeparam>
/// <typeparam name="TResponse">
/// The type of the response returned by the query.
/// </typeparam>
/// <remarks>
/// This interface extends <see cref="IPipelineBehavior{TRequest, TResponse}"/> and is intended
/// specifically for query-side pipeline behaviors in a CQRS architecture.
/// 
/// Query pipeline behaviors are used to apply cross-cutting concerns such as:
/// caching, logging, validation, or performance tracking, but are restricted to query operations only.
/// 
/// This separation ensures that command and query pipelines remain isolated and prevents
/// command behaviors from being executed in query flows.
/// </remarks>
public interface IQueryPipelineBehavior<TQuery, TResponse>
    : IPipelineBehavior<TQuery, TResponse>, IQueryBehaviorMarker
    where TQuery : IQuery<TResponse>;


/// <summary>
/// Marker interface used to indicate that a pipeline behavior is intended for query pipelines only.
/// </summary>
/// <remarks>
/// This interface does not define any members and exists purely for classification purposes within
/// the CQRS pipeline infrastructure.
/// 
/// It is used to distinguish query-specific pipeline behaviors from command behaviors during
/// dependency injection registration and pipeline composition.
/// 
/// Implementing this marker ensures that the behavior is treated as query-only and is excluded
/// from command pipelines, enforcing strict separation between read and write responsibilities.
/// </remarks>
public interface IQueryBehaviorMarker;