using MediatR;
using System.Diagnostics;

namespace DotNetBenchmarks.MediatrBenchmarkTypes;

public sealed class MediatRProfilingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var executed = await next(cancellationToken);

        stopwatch.Stop();

        //Console.WriteLine($"MediatR Profiling Behavior: Request {typeof(TRequest).Name} took {stopwatch.Elapsed.TotalMilliseconds}ms to execute.");

        return executed;
    }
}
