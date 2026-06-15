namespace Josephan.CQRS;

/// <summary>
/// Defines a sender for dispatching queries through the pipeline.
/// </summary>
public interface IQuerySender
{
    /// <summary>
    /// Dispatches a query and returns a result.
    /// </summary>
    /// <typeparam name="TResponse">The type of the result.</typeparam>
    /// <param name="query">The query to dispatch.</param>
    /// <returns>A task representing the asynchronous operation with the result.</returns>
    Task<TResponse> Send<TResponse>(IQuery<TResponse> query);

    /// <summary>
    /// Dispatches a query and returns a result.
    /// </summary>
    /// <typeparam name="TResponse">The type of the result.</typeparam>
    /// <param name="query">The query to dispatch.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation with the result.</returns>
    Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken);
}