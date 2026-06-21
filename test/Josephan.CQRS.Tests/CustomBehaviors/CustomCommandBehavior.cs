namespace Josephan.CQRS.Tests.CustomBehaviors;

public sealed class CustomCommandBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>, IPipelineBehaviorMarker
    where TRequest : IRequest<TResponse>
{
    public static int CallCount { get; private set; }

    public static void Reset()
    {
        CallCount = 0;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        CallCount++;

        return await next(request, cancellationToken);
    }
}