using Josephan.CQRS;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace K6_API_LoadTest.CQRS;

public sealed class CqrsProfilingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ConcurrentDictionary<Type, string> _typeNames = new();

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var executed = await next(request, cancellationToken);

        stopwatch.Stop();

        string typeName = _typeNames.GetOrAdd(typeof(TRequest), static t => t.Name);

        Console.WriteLine($"CQRS: Requst {typeName} took {stopwatch.Elapsed.TotalMilliseconds}ms to execute");

        return executed;
    }
}
