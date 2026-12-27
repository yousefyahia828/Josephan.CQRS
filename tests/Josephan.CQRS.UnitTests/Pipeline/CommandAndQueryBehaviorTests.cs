using Shouldly;
using Josephan.CQRS.UnitTests.Support;

namespace Josephan.CQRS.UnitTests.Pipeline;

public sealed class CommandAndQueryBehaviorTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TestHost CreateHost() => new(cqrs => cqrs
        .AddCommandBehavior(typeof(CommandBehavior<,>))
        .AddQueryBehavior(typeof(QueryBehavior<,>)));

    [Fact]
    public async Task VoidCommand_Should_RunOnlyCommandBehaviors()
    {
        using var host = CreateHost();

        await host.Sender.Send(new PingCommand(), Ct);

        host.Recorder.Events.ShouldBe(new[] { "Command before", "Handler", "Command after" });
    }

    [Fact]
    public async Task CommandWithResponse_Should_RunOnlyCommandBehaviors()
    {
        using var host = CreateHost();

        await host.Sender.Send(new EchoCommand("pong"), Ct);

        host.Recorder.Events.ShouldBe(new[] { "Command before", "Handler", "Command after" });
    }

    [Fact]
    public async Task Query_Should_RunOnlyQueryBehaviors()
    {
        using var host = CreateHost();

        await host.Sender.Send(new EchoQuery("pong"), Ct);

        host.Recorder.Events.ShouldBe(new[] { "Query before", "Handler", "Query after" });
    }
}
