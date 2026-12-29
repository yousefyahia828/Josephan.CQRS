using System.Diagnostics;
using Josephan.CQRS.Idempotency.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency.Validation;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal static class IdempotencyRegistrationCheck
{
    /// <summary>
    /// Finds the commands that implement <see cref="IIdempotentCommandBase"/> and have a registered handler
    /// while the idempotency behavior is not registered.
    /// </summary>
    public static IReadOnlyList<Type> FindUnprotectedCommands(IServiceCollection services)
    {
        var behaviorRegistered = services.Any(d =>
            d.ServiceType == typeof(IPipelineBehavior<,>) &&
            (d.ImplementationType == typeof(IdempotencyBehavior<,>) ||
             d.ImplementationType == typeof(PerContext.RoutedIdempotencyBehavior<,>)));

        if (behaviorRegistered)
        {
            return [];
        }

        return services
            .Select(d => d.ServiceType)
            .Where(IsCommandHandlerService)
            .Select(type => type.GetGenericArguments()[0])
            .Where(command =>
                !command.ContainsGenericParameters &&
                typeof(IIdempotentCommandBase).IsAssignableFrom(command))
            .Distinct()
            .OrderBy(command => command.FullName, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsCommandHandlerService(Type type)
    {
        if (!type.IsGenericType)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();

        return definition == typeof(ICommandHandler<>) ||
               definition == typeof(ICommandHandler<,>);
    }
}
