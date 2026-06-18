using Josephan.CQRS.Tests.Behaviors.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.Behaviors;

public sealed class CommandOnlyBehavior<TRequest, TResponse>
    : ICommandPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        OneSideExecutionOrder.Events.Add("Command Only Behavior");
        return await next(request, cancellationToken);
    }
}

public sealed class QueryOnlyBehavior<TRequest, TResponse>
    : IQueryPipelineBehavior<TRequest, TResponse>
    where TRequest : IQuery<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        OneSideExecutionOrder.Events.Add("Query Only Behavior");
        return await next(request, cancellationToken);
    }
}

public class OneSideBehaviorsTest
{
    [Fact]
    public async Task Command_Should_Pass_Through_CommandOnlyBehaviors_Only()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Command).Assembly);
            cfg.AddCommandBehavior(typeof(CommandOnlyBehavior<,>));
            cfg.AddQueryBehavior(typeof(QueryOnlyBehavior<,>));
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        OneSideExecutionOrder.Reset();

        // Act
        await sender.Send(new Command());

        // Assert
        Assert.Equal(
            [
                "Command Only Behavior",
                "Command Handler"
            ],
            OneSideExecutionOrder.Events);
    }

    [Fact]
    public async Task Query_Should_Pass_Through_QueryOnlyBehaviors_Only()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Command).Assembly);
            cfg.AddCommandBehavior(typeof(CommandOnlyBehavior<,>));
            cfg.AddQueryBehavior(typeof(QueryOnlyBehavior<,>));
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        OneSideExecutionOrder.Reset();

        // Act
        await sender.Send(new Query());

        // Assert
        Assert.Equal(
            [
                "Query Only Behavior",
                "Query Handler"
            ],
            OneSideExecutionOrder.Events);

        OneSideExecutionOrder.Reset();
    }
}
