using Josephan.CQRS.UnitTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.UnitTests.Pipeline;

public sealed class BehaviorOrderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Behaviors_Should_WrapTheHandlerInRegistrationOrder()
    {
        using var host = new TestHost(cqrs => cqrs
            .AddBehavior(typeof(FirstBehavior<,>))
            .AddBehavior(typeof(SecondBehavior<,>)));

        await host.Sender.Send(new PingCommand(), Ct);

        host.Recorder.Events.ShouldBe(new[]
        {
            "First before", "Second before", "Handler", "Second after", "First after"
        });
    }

    [Fact]
    public async Task Behavior_Should_BeAbleToSkipTheHandler()
    {
        using var host = new TestHost(cqrs => cqrs.AddBehavior<ShortCircuitBehavior>());

        var response = await host.Sender.Send(new EchoCommand("fresh"), Ct);

        response.ShouldBe("cached");
        host.Recorder.Events.ShouldBe(new[] { "Short circuit" });
    }

    [Fact]
    public async Task Behavior_Should_PassTheCancellationTokenToTheHandler()
    {
        using var host = new TestHost(cqrs => cqrs.AddBehavior(typeof(FirstBehavior<,>)));
        using var source = new CancellationTokenSource();

        await host.Sender.Send(new PingCommand(), source.Token);

        host.Recorder.Token.ShouldBe(source.Token);
    }

    [Fact]
    public async Task Behavior_Should_Run_When_RegisteredDirectlyInTheContainer()
    {
        using var host = new TestHost(
            configureServices: services => services.AddTransient(typeof(IPipelineBehavior<,>), typeof(FirstBehavior<,>)));

        await host.Sender.Send(new PingCommand(), Ct);
        await host.Sender.Send(new EchoQuery("pong"), Ct);

        host.Recorder.Events.ShouldBe(new[]
        {
            "First before", "Handler", "First after",
            "First before", "Handler", "First after"
        });
    }
}
