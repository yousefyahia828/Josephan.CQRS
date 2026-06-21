using Josephan.CQRS;
using System.Collections.Concurrent;
using System.Diagnostics;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal static class PipelineCache
{
    private static readonly ConcurrentDictionary<Type, Delegate> _cache = new();

    public static RequestHandlerDelegate<TRequest, TResponse> GetOrCreate<TRequest, TResponse>(
        IPipelineBehavior<TRequest, TResponse>[] behaviors,
        RequestHandlerDelegate<TRequest, TResponse> handler)
        where TRequest : IRequest<TResponse>
    {
        if (behaviors.Length == 0)
            return handler;

        var pipelineFactory =
            (Func<IPipelineBehavior<TRequest, TResponse>[], RequestHandlerDelegate<TRequest, TResponse>, RequestHandlerDelegate<TRequest, TResponse>>)
            _cache.GetOrAdd(typeof(TRequest), static _ => BuildPipeline<TRequest, TResponse>);

        return pipelineFactory(behaviors, handler);
    }

    private static RequestHandlerDelegate<TRequest, TResponse> BuildPipeline<TRequest, TResponse>(
        IPipelineBehavior<TRequest, TResponse>[] behaviors,
        RequestHandlerDelegate<TRequest, TResponse> handler)
        where TRequest : IRequest<TResponse>
    {
        var pipeline = handler;
        for (int i = behaviors.Length - 1; i >= 0; i--)
        {
            var next = pipeline;
            var behavior = behaviors[i];
            pipeline = (req, ct) => behavior.Handle(req, next, ct);
        }
        return pipeline;
    }
}