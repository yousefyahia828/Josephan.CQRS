using System.Diagnostics;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class Sender(
    IQuerySender querySender,
    ICommandSender commandSender) : ISender
{

    public Task Send(ICommand command, CancellationToken cancellationToken = default)
        => commandSender.Send(command, cancellationToken);

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
        => commandSender.Send(command, cancellationToken);

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
        => querySender.Send(query, cancellationToken);
}
