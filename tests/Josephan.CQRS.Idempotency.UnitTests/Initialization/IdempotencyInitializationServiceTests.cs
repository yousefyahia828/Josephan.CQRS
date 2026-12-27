using Josephan.CQRS.Idempotency.Initialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Initialization;

public sealed class IdempotencyInitializationServiceTests : IDisposable
{
    private ServiceProvider? _provider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _provider?.Dispose();

    private IdempotencyInitializationService CreateService(Action<IServiceCollection> registerStore)
    {
        var services = new ServiceCollection();
        registerStore(services);
        _provider = services.BuildServiceProvider();

        return new IdempotencyInitializationService(_provider.GetRequiredService<IServiceScopeFactory>());
    }

    [Fact]
    public async Task Starting_InitializesTheStoreOnce()
    {
        var store = Substitute.For<IIdempotencyStore, IIdempotencyStoreInitializer>();
        var initializer = (IIdempotencyStoreInitializer)store;
        var service = CreateService(services => services.AddSingleton(store));

        await service.StartingAsync(Ct);

        await initializer.Received(1).InitializeAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Starting_InitializesAScopedStoreToo()
    {
        var store = Substitute.For<IIdempotencyStore, IIdempotencyStoreInitializer>();
        var initializer = (IIdempotencyStoreInitializer)store;
        var service = CreateService(services => services.AddScoped(_ => store));

        await service.StartingAsync(Ct);

        await initializer.Received(1).InitializeAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Starting_StoreWithoutAnInitializer_DoesNothing()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var service = CreateService(services => services.AddSingleton(store));

        await service.StartingAsync(Ct);

        store.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Starting_WhenInitializationFails_TheExceptionStopsTheHost()
    {
        var store = Substitute.For<IIdempotencyStore, IIdempotencyStoreInitializer>();
        var initializer = (IIdempotencyStoreInitializer)store;
        initializer
            .When(x => x.InitializeAsync(Arg.Any<CancellationToken>()))
            .Do(_ => throw new InvalidOperationException("boom"));
        var service = CreateService(services => services.AddSingleton(store));

        await Should.ThrowAsync<InvalidOperationException>(() => service.StartingAsync(Ct));
    }

    [Fact]
    public void AddIdempotency_RegistersTheInitializationService()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();
        using var provider = services.BuildServiceProvider();

        provider.GetServices<IHostedService>().ShouldContain(s => s is IdempotencyInitializationService);
    }
}
