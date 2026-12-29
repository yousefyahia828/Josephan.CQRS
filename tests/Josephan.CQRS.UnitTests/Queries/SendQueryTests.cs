using Josephan.CQRS.UnitTests.Support;
using Shouldly;

namespace Josephan.CQRS.UnitTests.Queries;

public sealed class SendQueryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Send_Should_ReturnTheHandlerResponse()
    {
        using var host = new TestHost();

        var response = await host.Sender.Send(new EchoQuery("pong"), Ct);

        response.ShouldBe("pong");
    }

    [Fact]
    public async Task Send_Should_PassTheCancellationToken()
    {
        using var host = new TestHost();
        using var source = new CancellationTokenSource();

        await host.Sender.Send(new EchoQuery("pong"), source.Token);

        host.Recorder.Token.ShouldBe(source.Token);
    }

    [Fact]
    public async Task Send_Should_Throw_When_NoHandlerIsRegistered()
    {
        using var host = new TestHost();

        await Should.ThrowAsync<InvalidOperationException>(() => host.Sender.Send(new UnhandledQuery(), Ct));
    }
}
