using Josephan.CQRS;

namespace DotNetBenchmarks.CqrsBenchmarkTypes;

public sealed class CqrsQueryHandler : IQueryHandler<CqrsQuery, Unit>
{
    public Task<Unit> Handle(CqrsQuery query, CancellationToken cancellationToken)
    {
        return Task.FromResult(Unit.Value);
    }
}