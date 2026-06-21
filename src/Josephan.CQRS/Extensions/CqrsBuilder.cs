using Josephan.CQRS.Decorators;
using Josephan.CQRS.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Diagnostics;
using System.Reflection;

namespace Josephan.CQRS;

/// <summary>
/// Provides a fluent builder for configuring CQRS pipeline behaviors.
/// </summary>
/// <remarks>
/// Used to register pipeline behaviors that can intercept commands and queries,
/// such as validation, logging, caching, or transactional behaviors.
/// </remarks>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public sealed class CqrsBuilder(IServiceCollection services)
{
    private static readonly HashSet<Type> _supportedGenericTypes =
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
        typeof(INotificationHandler<>)
    ];

    /// <summary>
    /// Gets the underlying service collection used for registration.
    /// </summary>
    private IServiceCollection Services { get; } = services;

    private bool _decorated = false;


    /// <summary>
    /// Registers all command, query, and notification handlers
    /// found in the specified assemblies.
    /// </summary>
    /// <param name="assemblies">
    /// The assemblies to scan for handler implementations.
    /// </param>
    /// <returns>
    /// The current <see cref="CqrsBuilder"/> instance.
    /// </returns>
    public CqrsBuilder AddHandlersFromAssemblies(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        var handlerTypes = assemblies
            .Distinct()
            .SelectMany(assembly => GetLoadableTypes(assembly))
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .ToArray();

        List<ServiceDescriptor>? serviceDescriptors = null;

        foreach (var implementationType in handlerTypes)
        {
            foreach (var @interface in implementationType.GetInterfaces())
            {
                if (!@interface.IsGenericType)
                    continue;

                var definition = @interface.GetGenericTypeDefinition();

                if (!_supportedGenericTypes.Contains(definition))
                    continue;

                serviceDescriptors ??= [];

                serviceDescriptors.Add(
                    ServiceDescriptor.Scoped(@interface, implementationType));
            }
        }

        if (serviceDescriptors is not null)
        {
            Services.TryAddEnumerable(serviceDescriptors);
        }

        return this;
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null).ToArray()!;
        }
    }


    /// <summary>
    /// Registers a closed (non-open-generic) pipeline behavior
    /// that applies to all requests and responses (open-generic registration via DI).
    /// </summary>
    /// <remarks>
    /// Use this overload for concrete behavior types or closed generic implementations.
    /// For open-generic behaviors, use <see cref="AddBehavior(Type)"/>.
    /// </remarks>
    public CqrsBuilder AddBehavior<TBehavior>()
        where TBehavior : class, IPipelineBehaviorMarker
    {
        return AddBehavior(typeof(TBehavior));
    }

    /// <summary>
    /// Registers a pipeline behavior type.
    /// </summary>
    /// <param name="behaviorType">
    /// Must be either:
    /// - A closed generic type (e.g. LoggingBehavior&lt;T,TResult&gt;)
    /// - OR an open generic type definition (e.g. LoggingBehavior&lt;,&gt;)
    /// </param>
    /// <remarks>
    /// Open generic types are applied globally to all requests.
    /// </remarks>
    public CqrsBuilder AddBehavior(Type behaviorType)
    {
        EnsureGeneralPipelineBehavior(behaviorType);

        if (behaviorType.IsGenericTypeDefinition)
        {
            Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
        }
        else
        {
            var serviceType = behaviorType
                .GetInterfaces()
                .First(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));

            Services.AddTransient(serviceType, behaviorType);
        }

        return this;
    }

    /// <summary>
    /// Registers a strongly-typed pipeline behavior for a specific request/response pair.
    /// </summary>
    /// <remarks>
    /// This overload only supports closed generic or concrete behavior types.
    /// Open generic behaviors are not allowed here because they cannot be bound
    /// to a specific TRequest/TResponse pair.
    /// </remarks>
    public CqrsBuilder AddBehavior<TRequest, TResponse, TBehavior>()
        where TRequest : IRequest<TResponse>
        where TBehavior : class, IPipelineBehavior<TRequest, TResponse>
    {
        EnsureGeneralPipelineBehavior(typeof(TBehavior));

        Services.AddTransient<IPipelineBehavior<TRequest, TResponse>, TBehavior>();

        return this;
    }

    /// <summary>
    /// Registers a command-only pipeline behavior.
    /// </summary>
    public CqrsBuilder AddCommandBehavior<TBehavior>()
        where TBehavior : class, IPipelineBehaviorMarker
    {
        return AddCommandBehavior(typeof(TBehavior));
    }

    /// <summary>
    /// Registers a command-only pipeline behavior.
    /// </summary>
    public CqrsBuilder AddCommandBehavior(Type behaviorType)
    {
        EnsureCommandPipelineBehavior(behaviorType);


        if (behaviorType.IsGenericTypeDefinition)
        {
            Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
        }
        else
        {
            var serviceType = behaviorType
                .GetInterfaces()
                .First(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));

            Services.AddTransient(serviceType, behaviorType);
        }


        return this;
    }

    /// <summary>
    /// Registers a query-only pipeline behavior.
    /// </summary>
    public CqrsBuilder AddQueryBehavior<TBehavior>()
        where TBehavior : class, IPipelineBehaviorMarker
    {
        return AddQueryBehavior(typeof(TBehavior));
    }

    /// <summary>
    /// Registers a query-only pipeline behavior.
    /// </summary>
    public CqrsBuilder AddQueryBehavior(Type behaviorType)
    {
        EnsureQueryPipelineBehavior(behaviorType);

        if (behaviorType.IsGenericTypeDefinition)
        {
            Services.AddTransient(typeof(IPipelineBehavior<,>), behaviorType);
        }
        else
        {
            var serviceType = behaviorType
                .GetInterfaces()
                .First(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));

            Services.AddTransient(serviceType, behaviorType);
        }

        return this;
    }

    internal void ApplyDecorators()
    {
        if (_decorated)
        {
            return;
        }

        _decorated = true;

        Services.DecorateOpenGeneric(
            typeof(IQueryHandler<,>),
            typeof(QueryHandlerPipelineDecorator<,>));

        Services.DecorateOpenGeneric(
            typeof(ICommandHandler<>),
            typeof(CommandHandlerPipelineDecorator<>));

        Services.DecorateOpenGeneric(
            typeof(ICommandHandler<,>),
            typeof(CommandHandlerPipelineDecorator<,>));
    }

    private static void EnsureGeneralPipelineBehavior(Type behaviorType)
    {
        EnsureTypeIsPipelineBehavior(behaviorType);

        var interfaces = behaviorType.GetInterfaces();

        var isCommandBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(ICommandPipelineBehavior<,>));

        var isQueryBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IQueryPipelineBehavior<,>));

        if (isCommandBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' is a command-specific behavior. " +
                $"Use AddCommandBehavior() instead.");
        }

        if (isQueryBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' is a query-specific behavior. " +
                $"Use AddQueryBehavior() instead.");
        }
    }

    private static void EnsureCommandPipelineBehavior(Type behaviorType)
    {
        EnsureTypeIsPipelineBehavior(behaviorType);

        var interfaces = behaviorType.GetInterfaces();

        var isCommandBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(ICommandPipelineBehavior<,>));

        var isQueryBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IQueryPipelineBehavior<,>));

        if (!isCommandBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement ICommandPipelineBehavior<,>.");
        }

        if (isQueryBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' cannot implement both " +
                $"ICommandPipelineBehavior<,> and IQueryPipelineBehavior<,>.");
        }
    }

    private static void EnsureQueryPipelineBehavior(Type behaviorType)
    {
        EnsureTypeIsPipelineBehavior(behaviorType);

        var interfaces = behaviorType.GetInterfaces();

        var isCommandBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(ICommandPipelineBehavior<,>));

        var isQueryBehavior = interfaces.Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IQueryPipelineBehavior<,>));

        if (!isQueryBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' must implement IQueryPipelineBehavior<,>.");
        }

        if (isCommandBehavior)
        {
            throw new InvalidPipelineBehaviorException(
                $"'{behaviorType.Name}' cannot implement both " +
                $"ICommandPipelineBehavior<,> and IQueryPipelineBehavior<,>.");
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