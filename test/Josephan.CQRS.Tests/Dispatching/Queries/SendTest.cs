using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.Dispatching.Queries;

public sealed record PingPongQuery : IQuery<string>;

public sealed record UnhandledQuery : IQuery<string>;

public sealed class PingPongQueryHandler : IQueryHandler<PingPongQuery, string>
{
    public static int CallCount { get; private set; }

    public static void Reset() => CallCount = 0;

    public PingPongQueryHandler() => Reset();

    public static CancellationToken CancellationToken { get; set; }

    public Task<string> Handle(PingPongQuery query, CancellationToken cancellationToken)
    {
        CallCount++;

        CancellationToken = cancellationToken;

        return Task.FromResult("Pong");
    }
}

public class SendQueriesTest
{
    [Fact]
    public async Task Send_Should_Return_Handler_Response()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingPongQuery).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Act
        string response = await sender.Send(new PingPongQuery());

        // Assert
        response.Should().Be("Pong");
    }

    [Fact]
    public async Task Send_Should_Throw_When_QueryHandler_Is_Not_Registered()
    {
        //Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingPongQuery).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Act + Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.Send(new UnhandledQuery()));
    }

    [Fact]
    public async Task Send_Should_Propagate_CancellationToken()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingPongQuery).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        var cts = new CancellationTokenSource();

        // Act
        PingPongQueryHandler.CancellationToken = default;

        await sender.Send(new PingPongQuery(), cts.Token);

        // Assert
        Assert.Equal(cts.Token, PingPongQueryHandler.CancellationToken);
    }
}
