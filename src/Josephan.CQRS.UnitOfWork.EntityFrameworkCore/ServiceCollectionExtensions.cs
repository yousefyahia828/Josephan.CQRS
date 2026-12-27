using System.Diagnostics;
using Josephan.CQRS.UnitOfWork;
using Josephan.CQRS.UnitOfWork.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Entity Framework Core unit of work.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class EntityFrameworkUnitOfWorkServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IUnitOfWork"/> and <see cref="IDbTransactionAccessor"/> on top of
    /// <typeparamref name="TContext"/>, one instance per scope.
    /// </summary>
    /// <remarks>
    /// Also call <c>AddDbContext</c>, and <c>AddUnitOfWorkBehavior()</c> inside <c>AddCQRS</c>.
    /// The owner of the transaction calls <c>SaveChangesAsync</c> before committing. Code that owns an external
    /// transaction must save its changes itself. Retrying execution strategies
    /// (<c>EnableRetryOnFailure</c>) are not supported.
    /// </remarks>
    /// <typeparam name="TContext">The context whose transaction is used.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="InvalidOperationException">A unit of work or transaction accessor is already registered.</exception>
    public static IServiceCollection AddEntityFrameworkUnitOfWork<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        if (services.Any(d => d.ServiceType == typeof(IUnitOfWork) || d.ServiceType == typeof(IDbTransactionAccessor)))
        {
            throw new InvalidOperationException(
                "IUnitOfWork or IDbTransactionAccessor is already registered. Only one DbContext is supported.");
        }

        services.AddScoped<EfCoreUnitOfWork<TContext>>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<EfCoreUnitOfWork<TContext>>());
        services.AddScoped<IDbTransactionAccessor>(sp => sp.GetRequiredService<EfCoreUnitOfWork<TContext>>());

        return services;
    }
}
