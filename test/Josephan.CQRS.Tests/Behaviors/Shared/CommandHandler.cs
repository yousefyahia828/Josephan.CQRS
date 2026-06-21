namespace Josephan.CQRS.Tests.Behaviors.Shared;

public sealed class CommandHandler : ICommandHandler<Command>
{
    public Task Handle(Command command, CancellationToken cancellationToken)
    {
        OneSideExecutionOrder.Events.Add("Command Handler");
        return Task.CompletedTask;
    }
}
