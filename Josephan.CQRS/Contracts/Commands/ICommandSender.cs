namespace Josephan.CQRS;

/// <summary>
/// Defines a sender for dispatching commands through the pipeline.
/// </summary>
public interface ICommandSender
{
    /// <summary>
    /// Dispatches a command that produces no result.
    /// </summary>
    /// <param name="command">The command to dispatch.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task Send(ICommand command);

    /// <summary>
    /// Dispatches a command that produces no result.
    /// </summary>
    /// <param name="command">The command to dispatch.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task Send(ICommand command, CancellationToken cancellationToken);

    /// <summary>
    /// Dispatches a command and returns a result.
    /// </summary>
    /// <typeparam name="TResponse">The type of the result.</typeparam>
    /// <param name="command">The command to dispatch.</param>
    /// <returns>A task representing the asynchronous operation with the result.</returns>
    Task<TResponse> Send<TResponse>(ICommand<TResponse> command);

    /// <summary>
    /// Dispatches a command and returns a result.
    /// </summary>
    /// <typeparam name="TResponse">The type of the result.</typeparam>
    /// <param name="command">The command to dispatch.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation with the result.</returns>
    Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken);
}