namespace Josephan.CQRS.UnitTests.Support;

public sealed record PingCommand : ICommand;

public sealed record EchoCommand(string Text) : ICommand<string>;

public sealed record UnhandledCommand : ICommand;

public sealed class PingCommandHandler(Recorder recorder) : ICommandHandler<PingCommand>
{
    public Task Handle(PingCommand command, CancellationToken cancellationToken)
    {
        recorder.Token = cancellationToken;
        recorder.Add("Handler");
        return Task.CompletedTask;
    }
}

public sealed class EchoCommandHandler(Recorder recorder) : ICommandHandler<EchoCommand, string>
{
    public Task<string> Handle(EchoCommand command, CancellationToken cancellationToken)
    {
        recorder.Token = cancellationToken;
        recorder.Add("Handler");
        return Task.FromResult(command.Text);
    }
}
