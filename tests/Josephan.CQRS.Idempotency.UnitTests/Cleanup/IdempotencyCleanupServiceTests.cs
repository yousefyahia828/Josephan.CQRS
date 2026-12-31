using Josephan.CQRS.Idempotency.Cleanup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Cleanup;

public sealed class IdempotencyCleanupServiceTests : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly FakeTimeProvider _time = new();
    private readonly IdempotencyOptions _options = new() { CleanupInterval = Interval };
    private ServiceProvider? _provider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _provider?.Dispose();

    private IdempotencyCleanupService CreateService(IIdempotencyStore store)
    {
        var services = new ServiceCollection();
        services.AddSingleton(store);
        _provider = services.BuildServiceProvider();

        return new IdempotencyCleanupService(
            _options,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _time);
    }

    [Fact]
    public async Task EachInterval_RemovesExpiredKeysFromTheStore()
    {
        var store = Substitute.For<IIdempotencyStore, IExpiredKeyRemover>();
        var remover = (IExpiredKeyRemover)store;
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        remover.RemoveExpiredAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            called.TrySetResult();
            return 3;
        });
        using var service = CreateService(store);

        await service.StartAsync(Ct);
        _time.Advance(Interval);
        await called.Task.WaitAsync(Timeout, Ct);
        await service.StopAsync(Ct);

        await remover.Received(1).RemoveExpiredAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StoreWithoutRemover_StopsQuietly()
    {
        var store = Substitute.For<IIdempotencyStore>();
        using var service = CreateService(store);

        await service.StartAsync(Ct);
        _time.Advance(Interval);
        await service.ExecuteTask!.WaitAsync(Timeout, Ct);

        service.ExecuteTask.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task WhenTheRemoverThrows_KeepsRunningAndTriesAgain()
    {
        var store = Substitute.For<IIdempotencyStore, IExpiredKeyRemover>();
        var remover = (IExpiredKeyRemover)store;
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        remover.RemoveExpiredAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                first.TrySetResult();
                throw new InvalidOperationException("boom");
            }

            second.TrySetResult();
            return 0;
        });
        using var service = CreateService(store);

        await service.StartAsync(Ct);
        _time.Advance(Interval);
        await first.Task.WaitAsync(Timeout, Ct);
        _time.Advance(Interval);
        await second.Task.WaitAsync(Timeout, Ct);
        await service.StopAsync(Ct);

        calls.ShouldBe(2);
    }

    [Fact]
    public void AddIdempotency_RegistersTheCleanupService_ForAnyStore()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseFallbackStore(_ => Substitute.For<IIdempotencyStore>()));
        using var provider = services.BuildServiceProvider();

        provider.GetServices<IHostedService>().ShouldContain(s => s is IdempotencyCleanupService);
    }
}
