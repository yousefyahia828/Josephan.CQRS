using Josephan.CQRS.Decorators;
using Josephan.CQRS.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Josephan.CQRS;

/// <summary>
/// Provides extension methods for registering CQRS infrastructure services.
/// </summary>
/// <remarks>
/// Includes automatic registration of handlers, dispatchers, and pipeline behaviors,
/// along with optional configuration of custom behaviors and decorators.
/// </remarks>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all CQRS components including handlers, dispatchers, and pipeline behaviors
    /// from the specified assembly.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="assembly">The assembly to scan for CQRS handlers.</param>
    /// <param name="configure">
    /// Optional configuration callback used to register pipeline behaviors
    /// and customize CQRS pipeline options.
    /// </param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddCQRS(
        this IServiceCollection services,
        Assembly assembly,
        Action<CqrsBuilder>? configure = null)
        => services
            .AddHandlers(assembly)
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
    /// Scans the specified assembly and registers all CQRS handlers.
    /// </summary>
    private static IServiceCollection AddHandlers(
        this IServiceCollection services,
        Assembly assembly)
    {
        services.Scan(scan => scan
            .FromAssemblies(assembly)

            .AddClasses(c => c.AssignableTo(typeof(IQueryHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo(typeof(INotificationHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }

    /// <summary>
    /// Registers CQRS dispatching services such as command and query senders.
    /// </summary>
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
/// Provides a fluent builder for configuring CQRS pipeline behaviors.
/// </summary>
/// <remarks>
/// Used to register pipeline behaviors that can intercept commands and queries,
/// such as validation, logging, caching, or transactional behaviors.
/// </remarks>
public sealed class CqrsBuilder(IServiceCollection services)
{
    /// <summary>
    /// Gets the underlying service collection used for registration.
    /// </summary>
    public IServiceCollection Services { get; } = services;

    private bool _decorated = false;

    /// <summary>
    /// Registers an open-generic pipeline behavior applied to all requests.
    /// </summary>
    /// <typeparam name="TBehavior">The behavior type.</typeparam>
    public CqrsBuilder AddBehavior<TBehavior>()
        where TBehavior : class
    {
        Services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(TBehavior));
        return this;
    }

    /// <summary>
    /// Registers a pipeline behavior by runtime type.
    /// </summary>
    public CqrsBuilder AddBehavior(Type behaviorType)
    {
        Services.AddSingleton(typeof(IPipelineBehavior<,>), behaviorType);
        return this;
    }

    /// <summary>
    /// Registers a strongly-typed pipeline behavior for a specific request/response pair.
    /// </summary>
    public CqrsBuilder AddBehavior<TRequest, TResponse, TBehavior>()
        where TRequest : IRequest
        where TBehavior : class, IPipelineBehavior<TRequest, TResponse>
    {
        Services.AddSingleton<IPipelineBehavior<TRequest, TResponse>, TBehavior>();
        return this;
    }

    /// <summary>
    /// Registers a command-only pipeline behavior.
    /// </summary>
    /// <typeparam name="TBehavior">The behavior type.</typeparam>
    /// <remarks>
    /// Command-only behaviors are excluded from query pipelines.
    /// </remarks>
    public CqrsBuilder AddCommandBehavior<TBehavior>()
        where TBehavior : class, ICommandOnlyPipelineBehavior
    {
        Services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(TBehavior));
        return this;
    }

    /// <summary>
    /// Registers a command-only pipeline behavior by runtime type.
    /// </summary>
    public CqrsBuilder AddCommandBehavior(Type behaviorType)
    {
        if (!behaviorType.GetInterfaces()
             .Any(i => i == typeof(ICommandOnlyPipelineBehavior)))
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement ICommandOnlyPipelineBehavior.");

        Services.AddSingleton(typeof(IPipelineBehavior<,>), behaviorType);
        return this;
    }

    /// <summary>
    /// Applies pipeline decorators to handlers.
    /// </summary>
    /// <remarks>
    /// This method ensures decorators are applied only once.
    /// </remarks>
    internal void ApplyDecorators()
    {
        if (_decorated) return;
        _decorated = true;

        Services.TryDecorate(typeof(IQueryHandler<,>), typeof(QueryHandlerPipelineDecorator<,>));
        Services.TryDecorate(typeof(ICommandHandler<>), typeof(CommandHandlerPipelineDecorator<>));
        Services.TryDecorate(typeof(ICommandHandler<,>), typeof(CommandHandlerPipelineDecorator<,>));
    }
}