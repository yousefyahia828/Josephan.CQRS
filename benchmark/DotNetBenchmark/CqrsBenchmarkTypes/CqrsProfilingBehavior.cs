using Josephan.CQRS;
using System.Diagnostics;

namespace DotNetBenchmarks.CqrsBenchmarkTypes;

public sealed class CqrsProfilingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var executed = await next(request, cancellationToken);

        stopwatch.Stop();

        //Console.WriteLine($"CQRS Profiling Behavior: Request {typeof(TRequest).Name} took {stopwatch.Elapsed.TotalMilliseconds}ms to execute.");

        return executed;
    }
}
