using System.ComponentModel;
using Josephan.CQRS;
using Josephan.CQRS.UnitOfWork;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers unit of work contexts.
/// </summary>
public static class UnitOfWorkServiceCollectionExtensions
{
    /// <summary>
    /// Adds a unit of work for one context. Its <see cref="IUnitOfWork"/> must be registered as a keyed service
    /// with <paramref name="contextKey"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="contextKey">The key of the context.</param>
    /// <param name="configure">Selects the commands of the context.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddUnitOfWork(
        this IServiceCollection services,
        object contextKey,
        Action<UnitOfWorkBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(contextKey);

        var map = services
            .Where(d => !d.IsKeyedService && d.ServiceType == typeof(CommandContextMap))
            .Select(d => (CommandContextMap?)d.ImplementationInstance)
            .FirstOrDefault();

        if (map is null)
        {
            map = new CommandContextMap();
            services.AddSingleton(map);
            services.AddSingleton<IUnitOfWorkContexts>(new UnitOfWorkContexts(map));
            AddFirstBehavior(services);
        }

        map.AddContext(contextKey);
        configure?.Invoke(new UnitOfWorkBuilder(services, contextKey, map));

        return services;
    }

    /// <summary>
    /// Places the idempotency behavior inside the unit of work, whatever the order of the calls,
    /// and records that idempotency is set up. Josephan.CQRS.Idempotency calls this.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="behaviorType">The open generic pipeline behavior.</param>
    /// <returns>The same service collection.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddIdempotencyBehaviorInsideUnitOfWork(
        this IServiceCollection services,
        Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (services.Any(d => !d.IsKeyedService && d.ServiceType == typeof(IdempotencyRegistered)))
        {
            return services;
        }

        services.AddSingleton<IdempotencyRegistered>();

        // After the unit of work if it is there. Otherwise first, and a later unit of work goes before it.
        var first = -1;
        var unitOfWork = -1;

        for (var index = 0; index < services.Count; index++)
        {
            if (services[index].ServiceType != typeof(IPipelineBehavior<,>))
            {
                continue;
            }

            if (first < 0)
            {
                first = index;
            }

            if (services[index].ImplementationType == typeof(RoutedUnitOfWorkBehavior<,>))
            {
                unitOfWork = index;
            }
        }

        var position = unitOfWork >= 0 ? unitOfWork + 1 : first >= 0 ? first : services.Count;

        services.Insert(position, ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), behaviorType));

        return services;
    }

    // Before every other behavior, wherever AddCQRS is called.
    private static void AddFirstBehavior(IServiceCollection services)
    {
        var index = 0;

        while (index < services.Count && services[index].ServiceType != typeof(IPipelineBehavior<,>))
        {
            index++;
        }

        services.Insert(
            index,
            ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), typeof(RoutedUnitOfWorkBehavior<,>)));
    }
}
