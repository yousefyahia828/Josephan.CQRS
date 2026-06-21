using MediatR;

namespace DotNetBenchmarks.MediatrBenchmarkTypes;

public sealed class MediatRQueryHandler : IRequestHandler<MediatRQuery, string>
{
    public Task<string> Handle(
        MediatRQuery request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult("Dummy Result");
    }
}