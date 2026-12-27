using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.InMemory;
using Josephan.CQRS.Idempotency.Serialization;
using Josephan.CQRS.Idempotency.UnitTests.Support;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Behaviors;

public class IdempotencyBehaviorTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly JsonIdempotencySerializer _serializer = new();
    private readonly InMemoryIdempotencyStore _store;
    private readonly IdempotencyOptions _options = new()
    {
        Lease = TimeSpan.FromSeconds(30),
        Retention = TimeSpan.FromHours(1),
        CleanupInterval = TimeSpan.FromMinutes(5)
    };
    private readonly IdempotencyBehavior<CreateOrderCommand, OrderResult> _behavior;

    public IdempotencyBehaviorTests()
    {
        _store = new InMemoryIdempotencyStore(_time);
        _behavior = new IdempotencyBehavior<CreateOrderCommand, OrderResult>(
            _store, _serializer, _options);
    }

    private static CreateOrderCommand NewCommand(string item = "Book")
        => new(Guid.NewGuid(), item, 1);

    private static OrderResult ResultFor(CreateOrderCommand command)
        => new(Guid.NewGuid(), command.Item);

    private Task<OrderResult> Run(
        CreateOrderCommand command,
        Func<Task<OrderResult>> handler,
        CancellationToken? ct = null)
        => _behavior.Handle(command, (_, _) => handler(), ct ?? TestContext.Current.CancellationToken);

    private static TaskCompletionSource<OrderResult> NewGate()
        => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public async Task FirstCall_ExecutesHandlerAndReturnsItsResponse()
    {
        var command = NewCommand();
        var expected = ResultFor(command);
        var executions = 0;

        var result = await Run(command, () =>
        {
            executions++;
            return Task.FromResult(expected);
        });

        result.ShouldBe(expected);
        executions.ShouldBe(1);
    }

    [Fact]
    public async Task DuplicateAfterCompletion_ReturnsCachedResponse_WithoutExecutingHandler()
    {
        var command = NewCommand();
        var executions = 0;

        var first = await Run(command, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(command));
        });

        var second = await Run(command, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(command));
        });

        executions.ShouldBe(1);
        second.ShouldBe(first);
    }

    [Fact]
    public async Task DuplicateWhileInProgress_ThrowsInProgressException()
    {
        var command = NewCommand();
        var gate = NewGate();
        var executions = 0;
        var expected = ResultFor(command);

        var first = Run(command, () =>
        {
            executions++;
            return gate.Task;
        });

        var exception = await Should.ThrowAsync<IdempotencyInProgressException>(() => Run(command, () =>
            {
                executions++;
                return gate.Task;
            }));

        exception.Key.CommandId.ShouldBe(command.CommandId);
        exception.Key.CommandType.ShouldBe(typeof(CreateOrderCommand).FullName);

        gate.SetResult(expected);
        (await first).ShouldBe(expected);
        executions.ShouldBe(1);

        var retry = await Run(command, () => throw new InvalidOperationException("must not run"));
        retry.ShouldBe(expected);
    }

    [Fact]
    public async Task SameIdWithDifferentPayload_ThrowsMismatchException()
    {
        var command = NewCommand("Book");
        var executions = 0;

        await Run(command, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(command));
        });

        var changed = command with { Item = "Laptop" };

        var exception = await Should.ThrowAsync<IdempotencyKeyMismatchException>(() => Run(changed, () =>
            {
                executions++;
                return Task.FromResult(ResultFor(changed));
            }));

        exception.Key.CommandId.ShouldBe(command.CommandId);
        executions.ShouldBe(1);
    }

    [Fact]
    public async Task EmptyCommandId_ThrowsArgumentException_AndSkipsHandler()
    {
        var command = new CreateOrderCommand(Guid.Empty, "Book", 1);
        var executions = 0;

        await Should.ThrowAsync<ArgumentException>(() => Run(command, () =>
            {
                executions++;
                return Task.FromResult(ResultFor(command));
            }));

        executions.ShouldBe(0);
    }

    [Fact]
    public async Task HandlerThrows_PropagatesSameException_AndRetryExecutesAgain()
    {
        var command = NewCommand();
        var executions = 0;
        var failure = new InvalidOperationException("boom");

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => Run(command, () =>
            {
                executions++;
                throw failure;
            }));

        thrown.ShouldBeSameAs(failure);

        var expected = ResultFor(command);
        var result = await Run(command, () =>
        {
            executions++;
            return Task.FromResult(expected);
        });

        executions.ShouldBe(2);
        result.ShouldBe(expected);
    }

    [Fact]
    public async Task HandlerThrows_FailureIsNotCached()
    {
        var command = NewCommand();

        await Should.ThrowAsync<InvalidOperationException>(() => Run(command, () => throw new InvalidOperationException("boom")));

        var expected = ResultFor(command);
        var first = await Run(command, () => Task.FromResult(expected));
        var second = await Run(command, () => throw new InvalidOperationException("must not run"));

        first.ShouldBe(expected);
        second.ShouldBe(expected);
    }

    [Fact]
    public async Task CallerCancelledDuringHandler_ReleasesKey_AndRetryExecutes()
    {
        var command = NewCommand();
        using var cts = new CancellationTokenSource();

        await Should.ThrowAsync<OperationCanceledException>(() => Run(command, () =>
            {
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            }, cts.Token));

        var expected = ResultFor(command);
        var result = await Run(command, () => Task.FromResult(expected));

        result.ShouldBe(expected);
    }

    [Fact]
    public async Task AfterRetentionExpires_HandlerExecutesAgain()
    {
        var command = NewCommand();
        var executions = 0;

        await Run(command, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(command));
        });

        _time.Advance(_options.Retention + TimeSpan.FromSeconds(1));

        await Run(command, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(command));
        });

        executions.ShouldBe(2);
    }

    [Fact]
    public async Task LeaseExpiredWhileRunning_StaleCompletionDoesNotOverwriteNewerResult()
    {
        var command = NewCommand();
        var gate = NewGate();
        var slowResult = ResultFor(command);
        var fastResult = ResultFor(command);

        var slow = Run(command, () => gate.Task);

        _time.Advance(_options.Lease + TimeSpan.FromSeconds(1));

        var fast = await Run(command, () => Task.FromResult(fastResult));
        fast.ShouldBe(fastResult);

        gate.SetResult(slowResult);
        (await slow).ShouldBe(slowResult);

        var duplicate = await Run(command, () => throw new InvalidOperationException("must not run"));
        duplicate.ShouldBe(fastResult);
    }

    [Fact]
    public async Task SameIdDifferentCommandTypes_AreIndependent()
    {
        var id = Guid.NewGuid();
        var create = new CreateOrderCommand(id, "Book", 1);
        var cancel = new CancelOrderCommand(id);
        var cancelBehavior = new IdempotencyBehavior<CancelOrderCommand, string>(
            _store, _serializer, _options);
        var executions = 0;

        await Run(create, () =>
        {
            executions++;
            return Task.FromResult(ResultFor(create));
        });

        var cancelResult = await cancelBehavior.Handle(cancel, (_, _) =>
        {
            executions++;
            return Task.FromResult("cancelled");
        }, TestContext.Current.CancellationToken);

        cancelResult.ShouldBe("cancelled");
        executions.ShouldBe(2);
    }

    [Fact]
    public async Task ConcurrentDuplicates_ExecuteHandlerOnlyOnce()
    {
        var command = NewCommand();
        var gate = NewGate();
        var executions = 0;
        var expected = ResultFor(command);

        var calls = Enumerable.Range(0, 50).Select(_ => Task.Run(async () =>
        {
            try
            {
                return await Run(command, () =>
                {
                    Interlocked.Increment(ref executions);
                    return gate.Task;
                });
            }
            catch (IdempotencyInProgressException)
            {
                return null;
            }
        }, TestContext.Current.CancellationToken)).ToArray();

        await Task.Delay(200, TestContext.Current.CancellationToken);
        gate.SetResult(expected);

        var results = await Task.WhenAll(calls);

        executions.ShouldBe(1);
        results.ShouldContain(expected);
    }

    [Fact]
    public async Task CommandWithoutResponse_ExecutesOnlyOnce()
    {
        var behavior = new IdempotencyBehavior<VoidCommand, Unit>(_store, _serializer, _options);
        var command = new VoidCommand(Guid.NewGuid());
        var executions = 0;

        RequestHandlerDelegate<VoidCommand, Unit> next = (_, _) =>
        {
            executions++;
            return Task.FromResult(default(Unit));
        };

        await behavior.Handle(command, next, TestContext.Current.CancellationToken);
        await behavior.Handle(command, next, TestContext.Current.CancellationToken);

        executions.ShouldBe(1);
    }
}
