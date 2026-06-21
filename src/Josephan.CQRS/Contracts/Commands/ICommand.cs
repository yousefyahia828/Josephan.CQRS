namespace Josephan.CQRS;

/// <summary>
/// Marker interface for commands that produce no result.
/// </summary>
public interface ICommand : IRequest<Unit>;

/// <summary>
/// Marker interface for commands that produce a result.
/// </summary>
/// <typeparam name="TResponse">The type of the result.</typeparam>
public interface ICommand<TResponse> : IRequest<TResponse>;