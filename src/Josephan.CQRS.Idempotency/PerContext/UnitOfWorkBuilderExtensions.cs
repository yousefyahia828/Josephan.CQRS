using Josephan.CQRS;
using Josephan.CQRS.Idempotency;
using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.Cleanup;
using Josephan.CQRS.Idempotency.Initialization;
using Josephan.CQRS.Idempotency.PerContext;
using Josephan.CQRS.Idempotency.Serialization;
using Josephan.CQRS.Idempotency.Validation;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        AddSharedServices(services);

        if (services.Any(d => !d.IsKeyedService && d.ImplementationInstance is ContextStore c && c.Key.Equals(key)))
        {
            throw new InvalidOperationException($"{key} already has an idempotency store.");
        }

        services.AddSingleton(new ContextStore(key));
        services.AddKeyedScoped<IIdempotencyStore>(
            key, (sp, _) => factory(sp, sp.GetRequiredKeyedService<IDbTransactionAccessor>(key)));

        return builder;
    }

    private static void AddSharedServices(IServiceCollection services)
    {
        if (services.Any(d => !d.IsKeyedService && d.ServiceType == typeof(ContextStore)))
        {
            return;
        }

        if (services.Any(d => !d.IsKeyedService &&
                (d.ServiceType == typeof(IdempotencyOptions) ||
                 d.ImplementationType == typeof(IdempotencyBehavior<,>))))
        {
            throw new InvalidOperationException(
                "Remove AddIdempotency() and AddIdempotencyBehavior(). The store of each context replaces them.");
        }

        services.AddSingleton(new IdempotencyOptions());
        services.TryAddSingleton<IIdempotencySerializer, JsonIdempotencySerializer>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<IdempotencyInitializationService>();
        services.AddHostedService<IdempotencyCleanupService>();
        services.AddHostedService(sp => new IdempotencyRegistrationValidator(
            services, sp.GetRequiredService<IdempotencyOptions>()));
        services.AddHostedService(sp => new IdempotencyNameValidator(
            services, sp.GetRequiredService<IdempotencyOptions>()));

        AddBehaviorInsideUnitOfWork(services);
    }

    private static void AddBehaviorInsideUnitOfWork(IServiceCollection services)
    {
        var index = 0;

        while (services[index].ServiceType != typeof(IPipelineBehavior<,>) ||
               services[index].ImplementationType != typeof(RoutedUnitOfWorkBehavior<,>))
        {
            index++;
        }

        services.Insert(
            index + 1,
            ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), typeof(RoutedIdempotencyBehavior<,>)));
    }
}
