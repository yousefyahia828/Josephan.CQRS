using Josephan.CQRS.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Josephan.CQRS;

/// <summary>
/// Provides extension methods for registering CQRS infrastructure services.
/// </summary>
/// <remarks>
/// Includes automatic registration of handlers, dispatchers, and pipeline behaviors,
/// along with optional configuration of custom behaviors and decorators.
/// </remarks>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all CQRS components including handlers, dispatchers, and pipeline behaviors
    /// from the specified assembly.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="configure">
    /// Optional configuration callback used to register pipeline behaviors
    /// and customize CQRS pipeline options.
    /// </param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddCQRS(
        this IServiceCollection services,
        Action<CqrsBuilder>? configure = null)
        => services
            .AddDispatching()
            .ConfigureCQRS(configure);
    private static IServiceCollection ConfigureCQRS(
        this IServiceCollection services,
        Action<CqrsBuilder>? configure)
    {
        var builder = new CqrsBuilder(services);

        configure?.Invoke(builder);

        builder.ApplyDecorators();

        return services;
    }

    /// <summary>
    /// Registers CQRS dispatching services such as command and query senders.
    /// </summary>
    private static IServiceCollection AddDispatching(
        this IServiceCollection services)
    {
        services.AddScoped<ICommandSender, CommandSender>();
        services.AddScoped<IQuerySender, QuerySender>();

        services.AddScoped<ISender, Sender>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();

        return services;
    }
}
