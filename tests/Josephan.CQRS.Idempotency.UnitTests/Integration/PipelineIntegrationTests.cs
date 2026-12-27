using Josephan.CQRS.Idempotency.UnitTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Integration;

public sealed class ExecutionCounter
{
    private int _count;

    public int Count => _count;

    public void Increment() => Interlocked.Increment(ref _count);
}

public sealed record PingCommand(string Message) : ICommand<string>;

public sealed class CreateOrderHandler(ExecutionCounter counter)
    : ICommandHandler<CreateOrderCommand, OrderResult>
{
    public Task<OrderResult> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        counter.Increment();
        return Task.FromResult(new OrderResult(Guid.NewGuid(), command.Item));
    }
}

public sealed class PingHandler(ExecutionCounter counter)
    : ICommandHandler<PingCommand, string>
{
    public Task<string> Handle(PingCommand command, CancellationToken ct)
    {
        counter.Increment();
        return Task.FromResult(command.Message);
    }
}

public class PipelineIntegrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ExecutionCounter>();
        services.AddIdempotency();
        services.AddCQRS(options =>
        {
            options.AddHandlersFromAssemblies(typeof(PipelineIntegrationTests).Assembly);
            options.AddIdempotencyBehavior();
        });

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task DuplicateCommand_ExecutesHandlerOnce_AndReturnsSameResult()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var counter = provider.GetRequiredService<ExecutionCounter>();
        var command = new CreateOrderCommand(Guid.NewGuid(), "Book", 1);

        var first = await sender.Send(command, TestContext.Current.CancellationToken);
        var second = await sender.Send(command, TestContext.Current.CancellationToken);

        counter.Count.ShouldBe(1);
        second.ShouldBe(first);
    }

    [Fact]
    public async Task DifferentCommandIds_ExecuteSeparately()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var counter = provider.GetRequiredService<ExecutionCounter>();

        await sender.Send(new CreateOrderCommand(Guid.NewGuid(), "Book", 1), TestContext.Current.CancellationToken);
        await sender.Send(new CreateOrderCommand(Guid.NewGuid(), "Book", 1), TestContext.Current.CancellationToken);

        counter.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SameIdWithDifferentPayload_ThrowsMismatch()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var counter = provider.GetRequiredService<ExecutionCounter>();
        var id = Guid.NewGuid();

        await sender.Send(new CreateOrderCommand(id, "Book", 1), TestContext.Current.CancellationToken);

        await Should.ThrowAsync<IdempotencyKeyMismatchException>(() => sender.Send(new CreateOrderCommand(id, "Laptop", 1), TestContext.Current.CancellationToken));

        counter.Count.ShouldBe(1);
    }

    [Fact]
    public async Task NonIdempotentCommand_ExecutesEveryTime()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var counter = provider.GetRequiredService<ExecutionCounter>();

        var first = await sender.Send(new PingCommand("hi"), TestContext.Current.CancellationToken);
        var second = await sender.Send(new PingCommand("hi"), TestContext.Current.CancellationToken);

        first.ShouldBe("hi");
        second.ShouldBe("hi");
        counter.Count.ShouldBe(2);
    }
}
