using System.Diagnostics;
using Josephan.CQRS.Idempotency.InMemory;
using Josephan.CQRS.Idempotency.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Configures idempotency: the store, the serializer and the options.
/// </summary>
/// <remarks>
/// Exactly one store and one serializer can be chosen. When none is chosen,
/// the in-memory store and the JSON serializer are used.
/// </remarks>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public sealed class IdempotencyBuilder
{
    private bool _storeChosen;
    private bool _serializerChosen;

    internal IdempotencyBuilder(IServiceCollection services)
    {
        Services = services;
    }

    /// <summary>
    /// The service collection, for store implementations that need to register their own dependencies.
    /// </summary>
    public IServiceCollection Services { get; }

    /// <summary>
    /// The idempotency options (lease, retention and cleanup interval).
    /// </summary>
    public IdempotencyOptions Options { get; } = new();

    /// <summary>
    /// Uses the in-memory store. It is local to this process: keys are lost on restart
    /// and are not shared between instances.
    /// </summary>
    /// <returns>The same builder.</returns>
    /// <exception cref="InvalidOperationException">A store was already selected.</exception>
    public IdempotencyBuilder UseInMemory()
    {
        ChooseStore();

        Services.AddSingleton<InMemoryIdempotencyStore>();
        Services.AddSingleton<IIdempotencyStore>(
            sp => sp.GetRequiredService<InMemoryIdempotencyStore>());
        Services.AddHostedService<InMemoryStoreWarningService>();

        return this;
    }

    /// <summary>
    /// Uses a custom store type.
    /// </summary>
    /// <typeparam name="TStore">The store implementation.</typeparam>
    /// <param name="lifetime">The lifetime of the store. Defaults to singleton.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="InvalidOperationException">A store was already selected.</exception>
    public IdempotencyBuilder UseStore<TStore>(
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TStore : class, IIdempotencyStore
    {
        ChooseStore();

        Services.Add(new ServiceDescriptor(typeof(IIdempotencyStore), typeof(TStore), lifetime));

        return this;
    }

    /// <summary>
    /// Uses a custom store created by a factory.
    /// </summary>
    /// <param name="factory">Creates the store.</param>
    /// <param name="lifetime">The lifetime of the store. Defaults to singleton.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="InvalidOperationException">A store was already selected.</exception>
    public IdempotencyBuilder UseStore(
        Func<IServiceProvider, IIdempotencyStore> factory,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        ArgumentNullException.ThrowIfNull(factory);

        ChooseStore();

        Services.Add(new ServiceDescriptor(typeof(IIdempotencyStore), sp => factory(sp), lifetime));

        return this;
    }

    /// <summary>
    /// Uses a custom serializer type for stored responses and fingerprints.
    /// </summary>
    /// <typeparam name="TSerializer">The serializer implementation.</typeparam>
    /// <returns>The same builder.</returns>
    /// <exception cref="InvalidOperationException">A serializer was already selected.</exception>
    public IdempotencyBuilder UseSerializer<TSerializer>()
        where TSerializer : class, IIdempotencySerializer
    {
        ChooseSerializer();

        Services.AddSingleton<IIdempotencySerializer, TSerializer>();

        return this;
    }

    /// <summary>
    /// Uses a custom serializer instance for stored responses and fingerprints.
    /// </summary>
    /// <param name="serializer">The serializer to use.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="InvalidOperationException">A serializer was already selected.</exception>
    public IdempotencyBuilder UseSerializer(IIdempotencySerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(serializer);

        ChooseSerializer();

        Services.AddSingleton(serializer);

        return this;
    }

    internal void ApplyDefaults()
    {
        if (!_storeChosen)
        {
            UseInMemory();
        }

        if (!_serializerChosen)
        {
            UseSerializer<JsonIdempotencySerializer>();
        }
    }

    private void ChooseStore()
    {
        if (_storeChosen)
        {
            throw new InvalidOperationException(
                "A store was already selected. Call only one of UseInMemory() or UseStore().");
        }

        _storeChosen = true;
    }

    private void ChooseSerializer()
    {
        if (_serializerChosen)
        {
            throw new InvalidOperationException(
                "A serializer was already selected. Call UseSerializer() only once.");
        }

        _serializerChosen = true;
    }
}
