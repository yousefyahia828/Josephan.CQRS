using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.Dispatching.Commands;

public record PingCommand : ICommand;

public record UnhandledCommand : ICommand;

public record CancellationTokenCommand : ICommand;

public record PingPongCommand : ICommand<string>;

public sealed class PingCommandHandler : ICommandHandler<PingCommand>
{
    public static int CallCount { get; private set; }

    public static void Reset() => CallCount = 0;

    public PingCommandHandler() => Reset();

    public Task Handle(PingCommand command, CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.CompletedTask;
    }
}

public sealed class CancellationTokenCommandHandler
    : ICommandHandler<CancellationTokenCommand>
{
    public static CancellationToken RecivedCanellationToken { get; set; }

    public Task Handle(
        CancellationTokenCommand command,
        CancellationToken cancellationToken)
    {
        RecivedCanellationToken = cancellationToken;
        return Task.CompletedTask;
    }
}

public sealed class PingPongCommandHandler : ICommandHandler<PingPongCommand, string>
{
    public Task<string> Handle(
        PingPongCommand command,
        CancellationToken cancellationToken)
    {
        return Task.FromResult("Pong");
    }
}

public sealed class SendCommandTests
{
    [Fact]
    public async Task Send_Should_Invoke_CommandHandler()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingCommand).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Act
        await sender.Send(new PingCommand());

        // Assert
        Assert.Equal(1, PingCommandHandler.CallCount);
    }

    [Fact]
    public async Task Send_Should_Throw_When_CommandHandler_Is_Not_Registered()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingCommand).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Act + Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.Send(new UnhandledCommand()));
    }

    [Fact]
    public async Task Send_Should_Propagate_CancellationToken()
    {
        // Arrage
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingCommand).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        var cts = new CancellationTokenSource();

        // Act
        await sender.Send(new CancellationTokenCommand(), cts.Token);

        // Assert

        Assert.Equal(cts.Token, CancellationTokenCommandHandler.RecivedCanellationToken);
    }

    [Fact]
    public async Task Send_Should_Return_Handler_Response()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(PingCommand).Assembly);
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Act
        var response = await sender.Send(new PingPongCommand());

        // Assert 

        // Built-in assertion
        //Assert.Equal("Pong", response);

        // FluentAssertions Library
        response.Should().Be("Pong");
    }
}