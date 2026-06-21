namespace Josephan.CQRS;

/// <summary>
/// Marker interface for queries that produce a result.
/// </summary>
/// <typeparam name="TResponse">The type of the result.</typeparam>
public interface IQuery<TResponse> : IRequest<TResponse>;