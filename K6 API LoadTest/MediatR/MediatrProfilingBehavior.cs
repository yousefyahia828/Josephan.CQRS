using MediatR;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace K6_API_LoadTest.MediatR;

public sealed class MediatrProfilingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly ConcurrentDictionary<Type, string> _typeNames = new();

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var executed = await next(cancellationToken);

        stopwatch.Stop();

        string typeName = _typeNames.GetOrAdd(typeof(TRequest), static t => t.Name);

        Console.WriteLine($"MediatR: Requst {typeName} took {stopwatch.Elapsed.TotalMilliseconds}ms to execute");

        return executed;
    }
}
