using System.Collections.Concurrent;

namespace Josephan.CQRS.Decorators;

internal sealed class QueryHandlerPipelineDecorator<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    private static readonly ConcurrentDictionary<Type, Func<RequestHandlerDelegate<TQuery, TResponse>, RequestHandlerDelegate<TQuery, TResponse>>> _chainCache = new();

    private readonly RequestHandlerDelegate<TQuery, TResponse> _pipeline;

    public QueryHandlerPipelineDecorator(
        IQueryHandler<TQuery, TResponse> inner,
        IEnumerable<IPipelineBehavior<TQuery, TResponse>> behaviors)
    {
        var buildChain = _chainCache.GetOrAdd(typeof(TQuery), _ =>
        {
            var array = behaviors as IPipelineBehavior<TQuery, TResponse>[] ?? [.. behaviors];
            return innerDelegate => PipelineBuilder.Build(array, innerDelegate);
        });

        _pipeline = buildChain((req, token) => inner.Handle(req, token));
    }

    public Task<TResponse> Handle(TQuery query, CancellationToken ct = default)
        => _pipeline(query, ct);
}