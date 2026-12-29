using Josephan.CQRS.UnitOfWork;
using Josephan.CQRS.UnitOfWork.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Entity Framework Core unit of work.
/// </summary>
public static class EntityFrameworkUnitOfWorkServiceCollectionExtensions
{
    /// <summary>
    /// Runs the commands of a <typeparamref name="TContext"/> in its transaction.
    /// Call it once per context. <c>typeof(TContext)</c> is the key of its services.
    /// </summary>
    /// <typeparam name="TContext">The context. Register it with AddDbContext.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Selects the commands of the context. Optional with a single context.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddEntityFrameworkUnitOfWork<TContext>(
        this IServiceCollection services,
        Action<UnitOfWorkBuilder>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        var key = typeof(TContext);

        services.AddUnitOfWork((object)key, configure);

        services.TryAddKeyedScoped<IUnitOfWork>(
            key, (sp, _) => new EfCoreUnitOfWork<TContext>(sp.GetRequiredService<TContext>()));
        services.TryAddKeyedScoped<IDbTransactionAccessor>(
            key, (sp, _) => new EfCoreUnitOfWork<TContext>(sp.GetRequiredService<TContext>()));

        if (!services.Any(d => !d.IsKeyedService && d.ImplementationInstance is EntityFrameworkContext c && c.Type == key))
        {
            services.AddSingleton(new EntityFrameworkContext(key));
        }

        // The idempotency stores still ask for an unkeyed accessor. It only works with one context.
        services.TryAddScoped<IDbTransactionAccessor>(sp =>
        {
            var contexts = sp.GetServices<EntityFrameworkContext>().ToList();

            return contexts.Count == 1
                ? sp.GetRequiredKeyedService<IDbTransactionAccessor>(contexts[0].Type)
                : throw new InvalidOperationException(
                    "Idempotency does not support several DbContexts yet.");
        });

        return services;
    }
}
