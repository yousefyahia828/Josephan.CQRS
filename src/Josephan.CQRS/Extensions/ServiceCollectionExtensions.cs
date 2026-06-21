using Josephan.CQRS.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
            .AddCoreServices()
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
    private static IServiceCollection AddCoreServices(
        this IServiceCollection services)
    {
        List<ServiceDescriptor> serviceDescriptors =
        [
            ServiceDescriptor.Scoped(typeof(ICommandSender), typeof(CommandSender)),
            ServiceDescriptor.Scoped(typeof(IQuerySender), typeof(QuerySender)),
            ServiceDescriptor.Scoped(typeof(ISender), typeof(Sender)),
            ServiceDescriptor.Scoped(typeof(INotificationPublisher), typeof(NotificationPublisher)),
        ];

        services.TryAddEnumerable(serviceDescriptors);

        return services;
    }
}
