using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Josephan.CQRS.Tests.Dispatching.Notifications;

public sealed record Notification : INotification;

public sealed record UnhandledNotification : INotification;

public sealed class NotificationHandler : INotificationHandler<Notification>
{
    public static int CallCount { get; private set; }
    public static CancellationToken CancellationToken { get; set; }

    public static void Reset()
    {
        CallCount = 0;
        CancellationToken = default;
    }

    public async Task Handle(Notification notification, CancellationToken cancellationToken)
    {
        CallCount++;
        Counter.NotificationHandlerCalls++;
        CancellationToken = cancellationToken;

        await Task.Delay(200, cancellationToken);
    }
}

public sealed class NotificationHandler1 : INotificationHandler<Notification>
{
    public async Task Handle(Notification notification, CancellationToken cancellationToken)
    {
        Counter.NotificationHandlerCalls++;

        await Task.Delay(200, cancellationToken);
    }
}

public sealed class NotificationHandler2 : INotificationHandler<Notification>
{
    public async Task Handle(Notification notification, CancellationToken cancellationToken)
    {
        Counter.NotificationHandlerCalls++;

        await Task.Delay(200, cancellationToken);
    }
}

public static class Counter
{
    public static int NotificationHandlerCalls { get; set; }
}

public class NotificationTests
{
    [Fact]
    public async Task Publish_Should_Call_NotificationHandler()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        NotificationHandler.Reset();

        // Act
        await publisher.PublishAsync(new Notification());

        // Assert
        Assert.Equal(1, NotificationHandler.CallCount);
    }

    [Fact]
    public async Task Publish_Should_Call_All_NotificationHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        // Act
        Counter.NotificationHandlerCalls = 0;

        await publisher.PublishAsync(new Notification());

        // Assert
        Assert.Equal(3, Counter.NotificationHandlerCalls);
    }

    [Fact]
    public async Task Publish_Should_Propagate_CancellationToken()
    {
        // Arrange
        var services = new ServiceCollection();


        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        NotificationHandler.Reset();

        var cts = new CancellationTokenSource();

        // Act
        await publisher.PublishAsync(new Notification(), cancellationToken: cts.Token);

        // Assert
        Assert.Equal(cts.Token, NotificationHandler.CancellationToken);
    }

    [Fact]
    public async Task Publish_Should_Not_Throw_With_Unhandled_Notifications()
    {
        // Arrange
        var services = new ServiceCollection();


        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        // Act + Assert (No exception means passing) so no need to assert explictly
        await publisher.PublishAsync(new UnhandledNotification());
    }

    [Fact]
    public async Task Publish_Should_Invoke_Handlers_Sequentially()
    {
        // Arrange
        var services = new ServiceCollection();


        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        //Act
        var stopwatch = Stopwatch.StartNew();

        // Default is sequential
        await publisher.PublishAsync(new Notification());

        stopwatch.Stop();

        // Assert (Each Handler delays 200ms) x3 ie.. 200 → 200 → 200
        stopwatch.Elapsed.TotalMilliseconds.Should().BeGreaterThanOrEqualTo(600);
    }

    [Fact]
    public async Task Publish_Should_Invoke_Handlers_In_Parallel()
    {
        // Arrange
        var services = new ServiceCollection();


        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(Notification).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var publisher = provider.GetRequiredService<INotificationPublisher>();

        // Act
        var stopwatch = Stopwatch.StartNew();

        await publisher.PublishAsync(
            new Notification(),
            NotificationPublishingStrategy.Parallel);

        stopwatch.Stop();

        // Assert (Each Handler delays 200ms)
        // So total number is expected to be 200
        // But I'll test it to be for example less than 300 or 250

        stopwatch.Elapsed.TotalMilliseconds.Should().BeLessThan(250);
    }
}
