using Josephan.CQRS.Idempotency;
using Josephan.CQRS.Idempotency.PerContext;
using Josephan.CQRS.UnitOfWork;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Adds idempotency to a unit of work context.
/// </summary>
public static class IdempotencyUnitOfWorkBuilderExtensions
{
    /// <summary>
    /// Sets the idempotency store of the context. Store packages call this.
    /// </summary>
    /// <param name="builder">The context.</param>
    /// <param name="factory">Creates the store from the transaction accessor of the context.</param>
    /// <returns>The same builder.</returns>
    public static UnitOfWorkBuilder UseIdempotencyStore(
        this UnitOfWorkBuilder builder,
        Func<IServiceProvider, IDbTransactionAccessor, IIdempotencyStore> factory)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(factory);

        var services = builder.Services;
        var key = builder.ContextKey;

        IdempotencyServices.Ensure(services);

        if (services.Any(d => !d.IsKeyedService && d.ImplementationInstance is ContextStore c && c.Key.Equals(key)))
        {
            throw new InvalidOperationException($"{key} already has an idempotency store.");
        }

        services.AddSingleton(new ContextStore(key));
        services.AddKeyedScoped<IIdempotencyStore>(
            key, (sp, _) => factory(sp, sp.GetRequiredKeyedService<IDbTransactionAccessor>(key)));

        return builder;
    }
}
