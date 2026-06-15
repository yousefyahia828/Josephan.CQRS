namespace Josephan.CQRS.Tests.Behaviors.Shared;

public sealed class QueryHandler : IQueryHandler<Query, string>
{
    public Task<string> Handle(Query query, CancellationToken cancellationToken)
    {
        OneSideExecutionOrder.Events.Add("Query Handler");

        return Task.FromResult("Dummy result");
    }
}
