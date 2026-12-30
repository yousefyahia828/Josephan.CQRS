using Josephan.CQRS.UnitTests.Support;
using Shouldly;

namespace Josephan.CQRS.UnitTests.Commands;

public sealed class SendCommandTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Send_Should_InvokeTheHandlerOnce_When_CommandHasNoResponse()
    {
        using var host = new TestHost();

        await host.Sender.Send(new PingCommand(), Ct);

        host.Recorder.Events.ShouldBe(new[] { "Handler" });
    }

    [Fact]
    public async Task Send_Should_ReturnTheHandlerResponse()
    {
        using var host = new TestHost();

        var response = await host.Sender.Send(new EchoCommand("pong"), Ct);

        response.ShouldBe("pong");
    }

    [Fact]
    public async Task Send_Should_PassTheCancellationToken()
    {
        using var host = new TestHost();
        using var source = new CancellationTokenSource();

        await host.Sender.Send(new PingCommand(), source.Token);

        host.Recorder.Token.ShouldBe(source.Token);
    }

    [Fact]
    public async Task Send_Should_Throw_When_NoHandlerIsRegistered()
    {
        using var host = new TestHost();

        await Should.ThrowAsync<InvalidOperationException>(() => host.Sender.Send(new UnhandledCommand(), Ct));
    }
}
