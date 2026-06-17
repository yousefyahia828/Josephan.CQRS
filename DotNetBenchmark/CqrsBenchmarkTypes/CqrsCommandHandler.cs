using Josephan.CQRS;

namespace DotNetBenchmarks.CqrsBenchmarkTypes;

public sealed class CqrsCommandHandler : ICommandHandler<CqrsCommand>
{
    public Task Handle(CqrsCommand command, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

public sealed class CqrsCommandHandler2
    : ICommandHandler<CqrsCommandWithResponse, Unit>
{
    public Task<Unit> Handle(
        CqrsCommandWithResponse command,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Unit.Value);
    }
}