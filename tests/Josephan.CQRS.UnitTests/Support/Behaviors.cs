namespace Josephan.CQRS.UnitTests.Support;

public sealed class FirstBehavior<TRequest, TResponse>(Recorder recorder) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        recorder.Add("First before");
        var response = await next(request, cancellationToken);
        recorder.Add("First after");
        return response;
    }
}

public sealed class SecondBehavior<TRequest, TResponse>(Recorder recorder) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        recorder.Add("Second before");
        var response = await next(request, cancellationToken);
        recorder.Add("Second after");
        return response;
    }
}

public sealed class CommandBehavior<TRequest, TResponse>(Recorder recorder) : ICommandPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        recorder.Add("Command before");
        var response = await next(request, cancellationToken);
        recorder.Add("Command after");
        return response;
    }
}

public sealed class QueryBehavior<TRequest, TResponse>(Recorder recorder) : IQueryPipelineBehavior<TRequest, TResponse>
    where TRequest : IQuery<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        recorder.Add("Query before");
        var response = await next(request, cancellationToken);
        recorder.Add("Query after");
        return response;
    }
}

/// <summary>A closed behavior that never calls the handler.</summary>
public sealed class ShortCircuitBehavior(Recorder recorder) : IPipelineBehavior<EchoCommand, string>
{
    public Task<string> Handle(
        EchoCommand request,
        RequestHandlerDelegate<EchoCommand, string> next,
        CancellationToken cancellationToken)
    {
        recorder.Add("Short circuit");
        return Task.FromResult("cached");
    }
}
