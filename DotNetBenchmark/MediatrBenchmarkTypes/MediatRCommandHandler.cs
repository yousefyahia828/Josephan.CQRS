using MediatR;

namespace DotNetBenchmarks.MediatrBenchmarkTypes;

public sealed class MediatRCommandHandler : IRequestHandler<MediatRCommand>
{
    public Task Handle(MediatRCommand request, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

public sealed class MediatRCommandHandler2
    : IRequestHandler<MediatRCommandWithResponse, Unit>
{
    public Task<Unit> Handle(
        MediatRCommandWithResponse request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Unit.Value);
    }
}