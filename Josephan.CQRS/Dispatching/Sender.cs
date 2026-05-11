using System.Diagnostics;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
internal sealed class Sender(
    QuerySender querySender,
    CommandSender commandSender) : ISender
{
    public Task Send(ICommand command, CancellationToken ct = default)
        => commandSender.Send(command, ct);

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken ct = default)
        => commandSender.Send(command, ct);

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken ct = default)
        => querySender.Send(query, ct);
}
