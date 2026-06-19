using FluentAssertions;
using Josephan.CQRS.Tests.Behaviors;
using Josephan.CQRS.Tests.Behaviors.Shared;
using Josephan.CQRS.Tests.Dispatching.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.Registration;

public class RegistrationTests
{
    private static readonly HashSet<Type> _coreServicesType =
    [
        typeof(ICommandSender),
        typeof(IQuerySender),
        typeof(ISender),
        typeof(INotificationPublisher),
    ];

    [Fact]
    public void AddCQRS_Should_Register_Core_Services_Once()
    {
        // Arrage
        var services = new ServiceCollection();

        // Act
        services.AddCQRS();
        services.AddCQRS();
        services.AddCQRS();

        // Assert
        var coreServices = services
           .GroupBy(g => g.ServiceType)
           .Where(g => _coreServicesType.Contains(g.Key))
           .ToList();

        // All Registered Assertion
        coreServices.Should().HaveCount(_coreServicesType.Count);
        // All Registered Once Assertion
        coreServices.All(g => g.Count() == 1).Should().BeTrue();
    }


    [Fact]
    public void AddCQRS_Should_Register_CommandHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Command).Assembly);
        });

        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetRequiredService<ICommandHandler<Command>>());
    }

    [Fact]
    public void AddCQRS_Should_Register_QueryHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Query).Assembly);
        });

        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetRequiredService<IQueryHandler<Query, string>>());
    }

    [Fact]
    public void AddCQRS_Should_Register_NotificationHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotEmpty(provider.GetServices<INotificationHandler<Notification>>());
    }

    [Fact]
    public void AddCQRS_Should_Register_Open_Generic_Behavior()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(DummyCommand).Assembly);
            cfg.AddBehavior(typeof(TestBehavior1<,>));
        });

        var provider = services.BuildServiceProvider();

        // Act
        var behaviors =
            provider.GetServices<IPipelineBehavior<DummyCommand, Unit>>();

        // Assert
        Assert.Contains(
            behaviors,
            x => x.GetType() == typeof(TestBehavior1<DummyCommand, Unit>));
    }

    [Fact]
    public void AddCQRS_Should_Register_Closed_Generic_Behavior()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(DummyCommand).Assembly);
            cfg.AddBehavior<DummyCommand, Unit, ShortCircuitBehavior>();
        });

        var provider = services.BuildServiceProvider();

        // Act
        var behaviors =
            provider.GetServices<IPipelineBehavior<DummyCommand, Unit>>();

        // Assert
        Assert.Contains(
            behaviors,
            x => x.GetType() == typeof(ShortCircuitBehavior));
    }
}
