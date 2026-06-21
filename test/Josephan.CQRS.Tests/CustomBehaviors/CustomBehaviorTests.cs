using FluentAssertions;
using Josephan.CQRS.Tests.Behaviors;
using Josephan.CQRS.Tests.Behaviors.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.CustomBehaviors;

public class CustomBehaviorTests
{
    [Fact]
    public async Task External_DI_Behavior_Should_Be_Executed()
    {
        // Arrange
        CustomCommandBehavior<Command, Unit>.Reset();

        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Command).Assembly);
        });

        services.AddTransient(
            typeof(IPipelineBehavior<,>),
            typeof(CustomCommandBehavior<,>));

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        OneSideExecutionOrder.Reset();

        // Act
        await sender.Send(new Command());

        // Assert
        CustomCommandBehavior<Command, Unit>.CallCount
            .Should()
            .Be(1);
    }

    [Fact]
    public async Task External_DI_Behavior_Should_Be_Executed_For_Queries()
    {
        // Arrange
        CustomQueryBehavior<Query, string>.Reset();

        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Query).Assembly);
        });

        services.AddTransient(
            typeof(IPipelineBehavior<,>),
            typeof(CustomQueryBehavior<,>));

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        OneSideExecutionOrder.Reset();

        // Act
        await sender.Send(new Query());

        OneSideExecutionOrder.Events.Clear();

        // Assert
        CustomQueryBehavior<Query, string>.CallCount
            .Should()
            .Be(1);

    }
}
