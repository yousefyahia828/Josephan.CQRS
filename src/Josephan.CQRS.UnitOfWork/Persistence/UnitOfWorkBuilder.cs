using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Configures which commands belong to one database context.
/// </summary>
public sealed class UnitOfWorkBuilder
{
    private readonly CommandContextMap _map;

    internal UnitOfWorkBuilder(IServiceCollection services, object contextKey, CommandContextMap map)
    {
        Services = services;
        ContextKey = contextKey;
        _map = map;
    }

    /// <summary>The service collection being configured.</summary>
    public IServiceCollection Services { get; }

    /// <summary>The key of the context, used for its keyed services.</summary>
    public object ContextKey { get; }

    /// <summary>Takes the commands declared in the assembly.</summary>
    /// <param name="assembly">The assembly of the commands.</param>
    /// <returns>The same builder.</returns>
    public UnitOfWorkBuilder ForCommandsInAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return Add(command => command.Assembly == assembly);
    }

    /// <summary>Takes the commands in the namespace and its child namespaces.</summary>
    /// <param name="name">The full namespace.</param>
    /// <returns>The same builder.</returns>
    public UnitOfWorkBuilder ForCommandsInNamespace(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return Add(command =>
            command.Namespace == name ||
            command.Namespace?.StartsWith(name + ".", StringComparison.Ordinal) == true);
    }

    /// <summary>Takes the commands that implement or derive from the marker.</summary>
    /// <typeparam name="TMarker">The marker interface or base class.</typeparam>
    /// <returns>The same builder.</returns>
    public UnitOfWorkBuilder ForCommandsAssignableTo<TMarker>()
        => Add(command => typeof(TMarker).IsAssignableFrom(command));

    private UnitOfWorkBuilder Add(Func<Type, bool> selector)
    {
        _map.AddSelector(ContextKey, selector);
        return this;
    }
}
