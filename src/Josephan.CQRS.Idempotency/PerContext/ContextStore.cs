namespace Josephan.CQRS.Idempotency.PerContext;

// One per context that has an idempotency store.
internal sealed class ContextStore(object key)
{
    public object Key { get; } = key;

    // The unkeyed store of AddIdempotency, if any, followed by the store of each context.
    public static IEnumerable<IIdempotencyStore> All(IServiceProvider services)
    {
        if (services.GetService(typeof(IIdempotencyStore)) is IIdempotencyStore store)
        {
            yield return store;
        }

        var contexts = services.GetService(typeof(IEnumerable<ContextStore>)) as IEnumerable<ContextStore>;

        foreach (var context in contexts ?? [])
        {
            yield return Microsoft.Extensions.DependencyInjection.ServiceProviderKeyedServiceExtensions
                .GetRequiredKeyedService<IIdempotencyStore>(services, context.Key);
        }
    }
}
