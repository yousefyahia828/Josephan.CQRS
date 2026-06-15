using System.Diagnostics;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class Sender(
    IQuerySender querySender,
    ICommandSender commandSender) : ISender
{
    public Task Send(ICommand command)
        => commandSender.Send(command);

    public Task Send(ICommand command, CancellationToken cancellationToken)
        => commandSender.Send(command, cancellationToken);

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command)
        => commandSender.Send(command);

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
        => commandSender.Send(command, cancellationToken);

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query)
        => querySender.Send(query);

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken)
        => querySender.Send(query, cancellationToken);
}
