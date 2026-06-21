using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Tests.Behaviors;

public sealed record DummyCommand : ICommand;

public sealed class DummyCommandHandler : ICommandHandler<DummyCommand>
{
    public static int CallCount { get; private set; }
    public static CancellationToken CancellationToken { get; private set; }

    public static void Reset()
    {
        CallCount = 0;
        CancellationToken = default;
    }

    public Task Handle(DummyCommand command, CancellationToken cancellationToken)
    {
        CallCount++;
        CancellationToken = cancellationToken;

        ExecutionOrder.Events.Add("Handler");

        return Task.CompletedTask;
    }
}

public sealed class TestBehavior1<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        ExecutionOrder.Events.Add("Behavior 1 Before");

        var executed = await next(request, cancellationToken);

        ExecutionOrder.Events.Add("Behavior 1 After");

        return executed;
    }
}

public sealed class TestBehavior2<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        ExecutionOrder.Events.Add("Behavior 2 Before");

        var executed = await next(request, cancellationToken);

        ExecutionOrder.Events.Add("Behavior 2 After");

        return executed;
    }
}

public sealed class ShortCircuitBehavior
    : IPipelineBehavior<DummyCommand, Unit>
{
    public Task<Unit> Handle(
        DummyCommand request,
        RequestHandlerDelegate<DummyCommand, Unit> next,
        CancellationToken cancellationToken)
    {
        ExecutionOrder.Events.Add($"Closed Generic Behavior");
        return Task.FromResult(Unit.Value);
    }
}

public class BehaviorTest
{
    [Fact]
    public async Task Send_Should_Call_Behaviors_In_Registration_Order()
    {
        // Arrange
        ExecutionOrder.Reset();

        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(DummyCommand).Assembly);
            cfg.AddBehavior(typeof(TestBehavior1<,>));
            cfg.AddBehavior(typeof(TestBehavior2<,>));
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        DummyCommandHandler.Reset();
        ExecutionOrder.Reset();

        // Act
        await sender.Send(new DummyCommand());

        // Assert

        Assert.Equal(
            [
                "Behavior 1 Before",
                "Behavior 2 Before",
                "Handler",
                "Behavior 2 After",
                "Behavior 1 After"
            ],
            ExecutionOrder.Events);
    }

    [Fact]
    public async Task Send_Should_Not_Invoke_RequestHandler_When_Behavior_ShortCircuits()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(DummyCommand).Assembly);
            cfg.AddBehavior<DummyCommand, Unit, ShortCircuitBehavior>();
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        DummyCommandHandler.Reset();
        ExecutionOrder.Reset();

        // Act
        await sender.Send(new DummyCommand());

        // Assert
        Assert.Equal(0, DummyCommandHandler.CallCount);
    }

    [Fact]
    public async Task Send_Should_Propagate_CancellationToken_Through_Behavior_To_Handler()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddCQRS(cfg =>
        {
            cfg.AddHandlersFromAssemblies(typeof(DummyCommand).Assembly);
            cfg.AddBehavior(typeof(TestBehavior1<,>));
        });

        var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        DummyCommandHandler.Reset();
        ExecutionOrder.Reset();
        var cts = new CancellationTokenSource();

        // Act
        await sender.Send(new DummyCommand(), cts.Token);

        // Assert
        Assert.Equal(cts.Token, DummyCommandHandler.CancellationToken);
    }
}