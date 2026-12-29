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

        if (services.Any(d => !d.IsKeyedService && d.ImplementationType == typeof(UnitOfWorkBehavior<,>)))
        {
            throw new InvalidOperationException(
                "Remove AddUnitOfWorkBehavior(). AddUnitOfWork registers the behavior itself.");
        }

        var map = services
            .Where(d => !d.IsKeyedService && d.ServiceType == typeof(CommandContextMap))
            .Select(d => (CommandContextMap?)d.ImplementationInstance)
            .FirstOrDefault();

        if (map is null)
        {
            map = new CommandContextMap();
            services.AddSingleton(map);
            AddFirstBehavior(services);
        }

        map.AddContext(contextKey);
        configure?.Invoke(new UnitOfWorkBuilder(services, contextKey, map));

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
