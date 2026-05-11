using Josephan.CQRS.Decorators;
using Josephan.CQRS.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Josephan.CQRS;

/// <summary>
/// Extension methods for registering CQRS services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all CQRS handlers, dispatchers, and pipeline behaviors from the specified assembly.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assembly">The assembly to scan for handlers.</param>
    /// <param name="configure">An optional action to configure behaviors and other options.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddCQRS(
        this IServiceCollection services,
        Assembly assembly,
        Action<CqrsBuilder>? configure = null)
    {
        services
            .AddHandlers(assembly)
            .AddDispatching();

        var builder = new CqrsBuilder(services);

        configure?.Invoke(builder);

        builder.ApplyDecorators();

        return services;
    }

    private static IServiceCollection AddHandlers(
        this IServiceCollection services,
        Assembly assembly)
    {
        services.Scan(scan => scan
            .FromAssemblies(assembly)

            .AddClasses(c => c.AssignableTo(typeof(IQueryHandler<,>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<,>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(INotificationHandler<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }

    private static IServiceCollection AddDispatching(
        this IServiceCollection services)
    {
        services.AddScoped<QuerySender>();
        services.AddScoped<CommandSender>();

        services.AddScoped<ISender, Sender>();
        services.AddScoped<INotificationPublisher, NotificationPubliser>();

        return services;
    }
}

/// <summary>
/// Builder for configuring CQRS pipeline behaviors.
/// </summary>
public sealed class CqrsBuilder(IServiceCollection services)
{
    /// <summary>
    /// Gets the underlying service collection.
    /// </summary>
    public IServiceCollection Services { get; } = services;

    private bool _decorated = false;

    /// <summary>
    /// Registers an open-generic pipeline behavior.
    /// </summary>
    /// <typeparam name="TBehavior">The open-generic behavior type.</typeparam>
    /// <returns>The current builder instance.</returns>
    public CqrsBuilder AddBehavior<TBehavior>()
        where TBehavior : class
    {
        Services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(TBehavior));
        return this;
    }

    /// <summary>
    /// Registers an open-generic pipeline behavior by type.
    /// </summary>
    /// <param name="behaviorType">The open-generic behavior type.</param>
    /// <returns>The current builder instance.</returns>
    public CqrsBuilder AddBehavior(Type behaviorType)
    {
        Services.AddSingleton(typeof(IPipelineBehavior<,>), behaviorType);
        return this;
    }

    /// <summary>
    /// Registers a closed-generic pipeline behavior for a specific request and response type.
    /// </summary>
    /// <typeparam name="TRequest">The type of the request.</typeparam>
    /// <typeparam name="TResponse">The type of the response.</typeparam>
    /// <typeparam name="TBehavior">The behavior type.</typeparam>
    /// <returns>The current builder instance.</returns>
    public CqrsBuilder AddBehavior<TRequest, TResponse, TBehavior>()
        where TRequest : IRequest
        where TBehavior : class, IPipelineBehavior<TRequest, TResponse>
    {
        Services.AddSingleton<IPipelineBehavior<TRequest, TResponse>, TBehavior>();
        return this;
    }

    internal void ApplyDecorators()
    {
        if (_decorated) return;
        _decorated = true;

        Services.TryDecorate(typeof(IQueryHandler<,>), typeof(QueryHandlerPipelineDecorator<,>));
        Services.TryDecorate(typeof(ICommandHandler<>), typeof(CommandHandlerPipelineDecorator<>));
        Services.TryDecorate(typeof(ICommandHandler<,>), typeof(CommandHandlerPipelineDecorator<,>));
    }
}