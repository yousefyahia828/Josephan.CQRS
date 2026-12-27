using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.Cleanup;
using Josephan.CQRS.Idempotency.InMemory;
using Josephan.CQRS.Idempotency.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Registration;

public class AddIdempotencyTests
{
    [Fact]
    public void Default_UsesInMemoryStoreAsSingleton()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();
        using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<IIdempotencyStore>();

        store.ShouldBeOfType<InMemoryIdempotencyStore>();
        provider.GetRequiredService<IIdempotencyStore>().ShouldBeSameAs(store);
        provider.GetRequiredService<InMemoryIdempotencyStore>().ShouldBeSameAs(store);
    }

    [Fact]
    public void Default_RegistersCleanupServiceAndJsonSerializer()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();
        using var provider = services.BuildServiceProvider();

        provider.GetServices<IHostedService>().ShouldContain(s => s is IdempotencyCleanupService);
        provider.GetServices<IHostedService>().ShouldContain(s => s is InMemoryStoreWarningService);
        provider.GetRequiredService<IIdempotencySerializer>().ShouldBeOfType<JsonIdempotencySerializer>();
    }

    [Fact]
    public void Default_OptionsHaveSensibleDefaults()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IdempotencyOptions>();

        options.Retention.ShouldBe(TimeSpan.FromHours(24));
        options.Lease.ShouldBe(TimeSpan.FromMinutes(1));
        options.CleanupInterval.ShouldBe(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void ConfiguredOptions_AreApplied()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.Options.Retention = TimeSpan.FromHours(3));
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IdempotencyOptions>().Retention.ShouldBe(TimeSpan.FromHours(3));
    }

    [Fact]
    public void Builder_ExposesTheServiceCollection()
    {
        var services = new ServiceCollection();
        IServiceCollection? exposed = null;

        services.AddIdempotency(b => exposed = b.Services);

        exposed.ShouldBeSameAs(services);
    }

    [Fact]
    public void UseInMemory_Explicit_BehavesLikeDefault()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseInMemory());
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IIdempotencyStore>().ShouldBeOfType<InMemoryIdempotencyStore>();
    }

    [Fact]
    public void UseStore_Factory_UsesTheFactoryAsSingletonByDefault()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseStore(_ => store));
        using var provider = services.BuildServiceProvider();

        var descriptor = services.Where(d => d.ServiceType == typeof(IIdempotencyStore)).ShouldHaveSingleItem();

        provider.GetRequiredService<IIdempotencyStore>().ShouldBeSameAs(store);
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void UseStore_Factory_RespectsRequestedLifetime()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseStore(_ => store, ServiceLifetime.Scoped));

        var descriptor = services.Where(d => d.ServiceType == typeof(IIdempotencyStore)).ShouldHaveSingleItem();

        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void UseStore_Typed_RegistersTypeWithRequestedLifetime()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseStore<InMemoryIdempotencyStore>(ServiceLifetime.Scoped));

        var descriptor = services.Where(d => d.ServiceType == typeof(IIdempotencyStore)).ShouldHaveSingleItem();

        descriptor.ImplementationType.ShouldBe(typeof(InMemoryIdempotencyStore));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void UseStore_Custom_DoesNotRegisterInMemoryStoreOrCleanup()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseStore(_ => store));
        using var provider = services.BuildServiceProvider();

        provider.GetService<InMemoryIdempotencyStore>().ShouldBeNull();
        provider.GetServices<IHostedService>().ShouldNotContain(s => s is InMemoryStoreWarningService);
    }

    [Fact]
    public void ChoosingTwoStores_InMemoryThenCustom_Throws()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var services = new ServiceCollection();

        Should.Throw<InvalidOperationException>(() => services.AddIdempotency(b => b.UseInMemory().UseStore(_ => store)));
    }

    [Fact]
    public void ChoosingTwoStores_CustomThenInMemory_Throws()
    {
        var store = Substitute.For<IIdempotencyStore>();
        var services = new ServiceCollection();

        Should.Throw<InvalidOperationException>(() => services.AddIdempotency(b => b.UseStore(_ => store).UseInMemory()));
    }

    [Fact]
    public void UseSerializer_Instance_IsUsed()
    {
        var serializer = Substitute.For<IIdempotencySerializer>();
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseSerializer(serializer));
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IIdempotencySerializer>().ShouldBeSameAs(serializer);
    }

    [Fact]
    public void UseSerializer_Typed_RegistersTheType()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseSerializer<JsonIdempotencySerializer>());

        var descriptor = services.Where(d => d.ServiceType == typeof(IIdempotencySerializer)).ShouldHaveSingleItem();

        descriptor.ImplementationType.ShouldBe(typeof(JsonIdempotencySerializer));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void ChoosingTwoSerializers_Throws()
    {
        var first = Substitute.For<IIdempotencySerializer>();
        var second = Substitute.For<IIdempotencySerializer>();
        var services = new ServiceCollection();

        Should.Throw<InvalidOperationException>(() => services.AddIdempotency(b => b.UseSerializer(first).UseSerializer(second)));
    }

    [Fact]
    public void StoreRegisteredBefore_Throws()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IIdempotencyStore>());

        var exception = Should.Throw<InvalidOperationException>(() => services.AddIdempotency());

        exception.Message.ShouldContain(nameof(IIdempotencyStore), Case.Sensitive);
    }

    [Fact]
    public void SerializerRegisteredBefore_Throws()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IIdempotencySerializer>());

        var exception = Should.Throw<InvalidOperationException>(() => services.AddIdempotency());

        exception.Message.ShouldContain(nameof(IIdempotencySerializer), Case.Sensitive);
    }

    [Fact]
    public void CalledTwice_Throws()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();

        var exception = Should.Throw<InvalidOperationException>(() => services.AddIdempotency());

        exception.Message.ShouldContain("already", Case.Sensitive);
    }

    [Fact]
    public void ZeroLease_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentOutOfRangeException>(() => services.AddIdempotency(b => b.Options.Lease = TimeSpan.Zero));
    }

    [Fact]
    public void NegativeRetention_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentOutOfRangeException>(() => services.AddIdempotency(b => b.Options.Retention = TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void ZeroCleanupInterval_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentOutOfRangeException>(() => services.AddIdempotency(b => b.Options.CleanupInterval = TimeSpan.Zero));
    }

    [Fact]
    public void AddIdempotencyBehavior_RegistersTheCommandBehavior()
    {
        var services = new ServiceCollection();

        services.AddCQRS(c => c.AddIdempotencyBehavior());

        services.Where(d =>
            d.ServiceType == typeof(IPipelineBehavior<,>) &&
            d.ImplementationType == typeof(IdempotencyBehavior<,>)).ShouldHaveSingleItem();
    }

    [Fact]
    public void AddIdempotencyBehavior_CalledTwice_RegistersOnce()
    {
        var services = new ServiceCollection();

        services.AddCQRS(c => c.AddIdempotencyBehavior().AddIdempotencyBehavior());

        services.Where(d =>
            d.ServiceType == typeof(IPipelineBehavior<,>) &&
            d.ImplementationType == typeof(IdempotencyBehavior<,>)).ShouldHaveSingleItem();
    }
}
