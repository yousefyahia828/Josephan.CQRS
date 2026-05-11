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
        var filteredBehaviors = behaviors
            .Where(static x => x is not ICommandOnlyPipelineBehavior)
            .ToArray();

        _pipeline = PipelineBuilder.Build(
            filteredBehaviors,
            (req, token) => inner.Handle(req, token));
    }

    public Task<TResponse> Handle(
        TQuery query,
        CancellationToken ct = default)
        => _pipeline(query, ct);
}