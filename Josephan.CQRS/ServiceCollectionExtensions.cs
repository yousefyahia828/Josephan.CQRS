using Josephan.CQRS.Decorators;
using Josephan.CQRS.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Reflection;

namespace Josephan.CQRS;

/// <summary>
/// Provides extension methods for registering CQRS infrastructure services.
/// </summary>
/// <remarks>
/// Includes automatic registration of handlers, dispatchers, and pipeline behaviors,
/// along with optional configuration of custom behaviors and decorators.
/// </remarks>
[DebuggerStepThrough]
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
[DebuggerStepThrough]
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
        where TBehavior : class, IPipelineBehaviorMarker
    {
        Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TBehavior));
        return this;
    }

    /// <summary>
    /// Registers a pipeline behavior by runtime type.
    /// </summary>
    public CqrsBuilder AddBehavior(Type behaviorType)
    {
        EnsureTypeIsPipelineBehavior(behaviorType);

        Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
        return this;
    }

    /// <summary>
    /// Registers a strongly-typed pipeline behavior for a specific request/response pair.
    /// </summary>
    public CqrsBuilder AddBehavior<TRequest, TResponse, TBehavior>()
        where TRequest : IRequest<TResponse>
        where TBehavior : class, IPipelineBehavior<TRequest, TResponse>
    {
        Services.AddTransient<IPipelineBehavior<TRequest, TResponse>, TBehavior>();
        return this;
    }

    /// <summary>
    /// Registers a command-only pipeline behavior by runtime type.
    /// </summary>
    public CqrsBuilder AddCommandBehavior(Type behaviorType)
    {
        EnsureNotMixedPipelineBehavior(behaviorType);

        if (!behaviorType.GetInterfaces()
            .Any(i => i.IsGenericType &&
                      i.GetGenericTypeDefinition() == typeof(ICommandPipelineBehavior<,>)))
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement ICommandPipelineBehavior<,>.");
        }

        Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
        return this;
    }

    /// <summary>
    /// Registers a query-only pipeline behavior by runtime type.
    /// </summary>
    public CqrsBuilder AddQueryBehavior(Type behaviorType)
    {
        EnsureNotMixedPipelineBehavior(behaviorType);

        if (!behaviorType.GetInterfaces()
            .Any(i => i.IsGenericType &&
                      i.GetGenericTypeDefinition() == typeof(IQueryPipelineBehavior<,>)))
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement IQueryPipelineBehavior<,>.");
        }

        Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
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

    private static void EnsureNotMixedPipelineBehavior(Type behaviorType)
    {
        var interfaces = behaviorType.GetInterfaces();

        var isCommand = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(ICommandPipelineBehavior<,>));

        var isQuery = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IQueryPipelineBehavior<,>));

        if (isCommand && isQuery)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' cannot implement both ICommandPipelineBehavior<,> and IQueryPipelineBehavior<,>.");
        }
    }

    private static void EnsureTypeIsPipelineBehavior(Type behaviorType)
    {
        var interfaces = behaviorType.GetInterfaces();

        var isBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));

        if (!isBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement IPipelineBehavior<,>.");
        }
    }
}