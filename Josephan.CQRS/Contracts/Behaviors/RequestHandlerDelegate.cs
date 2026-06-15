namespace Josephan.CQRS;

/// <summary>
/// Represents a handler delegate for the next step in the pipeline.
/// </summary>
/// <typeparam name="TRequest">The type of the request.</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
/// <param name="request">The request instance.</param>
/// <param name="cancellationToken">A token to cancel the operation.</param>
/// <returns>A task representing the asynchronous operation with the response.</returns>
public delegate Task<TResponse> RequestHandlerDelegate<TRequest, TResponse>(
    TRequest request,
    CancellationToken cancellationToken)
    where TRequest : IRequest<TResponse>;
