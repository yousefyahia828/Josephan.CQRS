using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Josephan.CQRS.UnitTests.Support;

namespace Josephan.CQRS.UnitTests.Notifications;

public sealed class PublishTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(NotificationPublishingStrategy.Sequential)]
    [InlineData(NotificationPublishingStrategy.Parallel)]
    public async Task Publish_Should_CallEveryHandler(NotificationPublishingStrategy strategy)
    {
        using var host = new TestHost();

        await host.Publisher.PublishAsync(new OrderPlaced(), strategy, Ct);

        host.Recorder.Events.Count(e => e == "end").ShouldBe(2);
    }

    [Fact]
    public async Task Publish_Should_CallASingleHandler()
    {
        using var host = new TestHost();

        await host.Publisher.PublishAsync(new SingleHandlerEvent(), cancellationToken: Ct);

        host.Recorder.Events.ShouldBe(new[] { "start", "end" });
    }

    [Fact]
    public async Task Publish_Should_RunHandlersOneAtATime_ByDefault()
    {
        using var host = new TestHost();

        await host.Publisher.PublishAsync(new OrderPlaced(), cancellationToken: Ct);

        host.Recorder.Events.ShouldBe(new[] { "start", "end", "start", "end" });
    }

    [Fact]
    public async Task Publish_Should_RunHandlersAtTheSameTime_When_Parallel()
    {
        using var host = new TestHost(configureServices: services => services.AddSingleton<Rendezvous>());

        // Times out inside the handlers if they run one after the other.
        await host.Publisher.PublishAsync(new RendezvousEvent(), NotificationPublishingStrategy.Parallel, Ct);
    }

    [Fact]
    public async Task Publish_Should_PassTheCancellationToken()
    {
        using var host = new TestHost();
        using var source = new CancellationTokenSource();

        await host.Publisher.PublishAsync(new SingleHandlerEvent(), cancellationToken: source.Token);

        host.Recorder.Token.ShouldBe(source.Token);
    }

    [Fact]
    public async Task Publish_Should_DoNothing_When_ThereIsNoHandler()
    {
        using var host = new TestHost();

        await Should.NotThrowAsync(() => host.Publisher.PublishAsync(new UnhandledEvent(), cancellationToken: Ct));
    }

    [Theory]
    [InlineData(NotificationPublishingStrategy.Sequential)]
    [InlineData(NotificationPublishingStrategy.Parallel)]
    public async Task Publish_Should_RunEveryHandlerAndReportAllFailures(NotificationPublishingStrategy strategy)
    {
        using var host = new TestHost();

        var exception = await Should.ThrowAsync<BroadcastFailedException>(
            () => host.Publisher.PublishAsync(new FailingEvent(), strategy, Ct));

        exception.TypedExceptions.Select(e => e.Type).ShouldBe(
            new[] { typeof(FirstFailingHandler), typeof(SecondFailingHandler) }, ignoreOrder: true);
        host.Recorder.Events.ShouldBe(new[] { "start", "end" });
    }

    [Fact]
    public async Task Publish_Should_WrapTheFailureOfASingleHandler()
    {
        using var host = new TestHost();

        var exception = await Should.ThrowAsync<BroadcastFailedException>(
            () => host.Publisher.PublishAsync(new SingleFailingEvent(), cancellationToken: Ct));

        var failure = exception.TypedExceptions.ShouldHaveSingleItem();
        failure.Type.ShouldBe(typeof(OnlyFailingHandler));
        failure.Exception.ShouldBeOfType<InvalidOperationException>();
    }
}
