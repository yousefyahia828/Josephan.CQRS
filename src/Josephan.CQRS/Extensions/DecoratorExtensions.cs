using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Josephan.CQRS.Extensions;

/// <summary>
/// Provides extensions for decorating registered services.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal static class DecoratorExtensions
{
    /// <summary>
    /// Replaces the last registration of the specified service type with a
    /// decorator that wraps the original implementation.
    ///
    /// The original service instance is resolved using its registered
    /// implementation and injected into the specified decorator type.
    /// This enables cross-cutting concerns such as logging, validation,
    /// caching, metrics, and transactions to be applied transparently.
    ///
    /// If no registration for the specified service type exists, the service
    /// collection is returned unchanged.
    /// </summary>
    /// <param name="services">
    /// The service collection containing the registration to decorate.
    /// </param>
    /// <param name="serviceType">
    /// The service type to decorate.
    /// </param>
    /// <param name="decoratorType">
    /// The decorator type that wraps the original implementation.
    /// The decorator must expose a constructor accepting the decorated service.
    /// </param>
    /// <returns>
    /// The updated service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="serviceType"/> or
    /// <paramref name="decoratorType"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection Decorate(
        this IServiceCollection services,
        Type serviceType,
        Type decoratorType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(decoratorType);

        var descriptor = services.LastOrDefault(d => d.ServiceType == serviceType);

        if (descriptor is null)
            return services;

        services.Remove(descriptor);
        services.Add(BuildDecorated(descriptor, decoratorType));

        return services;
    }

    /// <summary>
    /// Decorates all currently registered closed forms of an open generic
    /// service type (e.g. IRequestHandler&lt;,&gt;) with the provided open
    /// generic decorator type (e.g. LoggingDecorator&lt;,&gt;).
    ///
    /// Every existing registration whose ServiceType is a closed construction
    /// of <paramref name="openServiceType"/> is replaced with a factory that
    /// resolves the original implementation and passes it to a closed
    /// construction of <paramref name="openDecoratorType"/>.
    ///
    /// Registrations added after this call are not decorated. Call this method
    /// after all handlers (or other services) have been registered.
    /// </summary>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="openServiceType">
    /// The open generic service type to match, e.g. typeof(IRequestHandler&lt;,&gt;).
    /// </param>
    /// <param name="openDecoratorType">
    /// The open generic decorator type, e.g. typeof(LoggingDecorator&lt;,&gt;).
    /// Must accept the service type as a constructor parameter.
    /// </param>
    /// <returns>The updated service collection.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any argument is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when either type is not an open generic definition.
    /// </exception>
    /// <param name="decoratedServiceTypes">
    /// A set tracking which closed service types have already been decorated.
    /// Callers should pass a set that persists across multiple registration
    /// calls (e.g. multiple <c>AddCQRS</c> calls against the same
    /// <see cref="IServiceCollection"/>) so that handlers registered by one
    /// call are not re-wrapped by a later call, while handlers registered
    /// later still get decorated exactly once.
    /// </param>
    public static IServiceCollection DecorateOpenGeneric(
        this IServiceCollection services,
        Type openServiceType,
        Type openDecoratorType,
        HashSet<Type> decoratedServiceTypes)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(openServiceType);
        ArgumentNullException.ThrowIfNull(openDecoratorType);
        ArgumentNullException.ThrowIfNull(decoratedServiceTypes);

        if (!openServiceType.IsGenericTypeDefinition)
            throw new ArgumentException(
                $"'{openServiceType}' must be an open generic type definition.",
                nameof(openServiceType));

        if (!openDecoratorType.IsGenericTypeDefinition)
            throw new ArgumentException(
                $"'{openDecoratorType}' must be an open generic type definition.",
                nameof(openDecoratorType));

        var descriptors = services
            .Where(d => IsClosedFormOf(d.ServiceType, openServiceType))
            .Where(d => !decoratedServiceTypes.Contains(d.ServiceType))
            .ToList();

        foreach (var descriptor in descriptors)
        {
            Type closedDecoratorType = openDecoratorType
                .MakeGenericType(descriptor.ServiceType.GetGenericArguments());

            services.Remove(descriptor);
            services.Add(BuildDecorated(descriptor, closedDecoratorType));

            decoratedServiceTypes.Add(descriptor.ServiceType);
        }

        return services;
    }


    /// <summary>
    /// Produces a new <see cref="ServiceDescriptor"/> that wraps
    /// <paramref name="inner"/> with <paramref name="decoratorType"/>,
    /// preserving the original service type and lifetime.
    /// </summary>
    private static ServiceDescriptor BuildDecorated(
        ServiceDescriptor inner,
        Type decoratorType)
        => ServiceDescriptor.Describe(
            inner.ServiceType,
            provider => ActivatorUtilities.CreateInstance(
                provider,
                decoratorType,
                ResolveInner(provider, inner)),
            inner.Lifetime);

    /// <summary>
    /// Resolves the concrete instance described by <paramref name="descriptor"/>
    /// from the given <paramref name="provider"/>, regardless of how it was
    /// originally registered (instance, factory, or implementation type).
    /// </summary>
    private static object ResolveInner(
        IServiceProvider provider,
        ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is not null)
            return descriptor.ImplementationInstance;

        if (descriptor.ImplementationFactory is not null)
            return descriptor.ImplementationFactory(provider);

        if (descriptor.ImplementationType is not null)
            return ActivatorUtilities.CreateInstance(
                provider,
                descriptor.ImplementationType);

        throw new InvalidOperationException(
            $"Cannot resolve inner service for '{descriptor.ServiceType}'.");
    }

    private static bool IsClosedFormOf(Type serviceType, Type openGenericType)
        => serviceType.IsGenericType
           && !serviceType.IsGenericTypeDefinition
           && serviceType.GetGenericTypeDefinition() == openGenericType;
}