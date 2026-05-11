namespace Josephan.CQRS.Decorators;

internal sealed class QueryHandlerPipelineDecorator<TQuery, TResponse>
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    private readonly RequestHandlerDelegate<TQuery, TResponse> _pipeline;

    public QueryHandlerPipelineDecorator(
        IQueryHandler<TQuery, TResponse> inner,
        IEnumerable<IPipelineBehavior<TQuery, TResponse>> behaviors)
    {
        Console.WriteLine(behaviors.Count());

        var filtered = behaviors
            .Where(b => b is not ICommandBehaviorMarker)
            .ToArray();

        Console.WriteLine(filtered.Length);

        _pipeline = PipelineBuilder.Build(
            filtered,
            (req, token) => inner.Handle(req, token));
    }

    public Task<TResponse> Handle(
        TQuery query,
        CancellationToken ct = default)
        => _pipeline(query, ct);
}