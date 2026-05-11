namespace Josephan.CQRS.Decorators;

internal static class PipelineBuilder
{
    public static RequestHandlerDelegate<TRequest, TResponse> Build<TRequest, TResponse>(
        IEnumerable<IPipelineBehavior<TRequest, TResponse>> behaviors,
        RequestHandlerDelegate<TRequest, TResponse> handler)
        where TRequest : IRequest
    {
        var array = behaviors as IPipelineBehavior<TRequest, TResponse>[]
                    ?? [.. behaviors];

        return PipelineCache.GetOrCreate(
            array,
            handler);
    }
}