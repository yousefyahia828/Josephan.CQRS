using Josephan.CQRS.Idempotency.PerContext;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency.Validation;

internal static class IdempotencyRegistrationCheck
{
    public static IReadOnlyList<Type> FindCommandsWithoutStore(IServiceCollection services)
    {
        // A fallback store takes every command that its context does not.
        if (services.Any(d => !d.IsKeyedService && d.ServiceType == typeof(IIdempotencyStore)))
        {
            return [];
        }

        var map = services
            .Where(d => !d.IsKeyedService && d.ServiceType == typeof(CommandContextMap))
            .Select(d => (CommandContextMap?)d.ImplementationInstance)
            .FirstOrDefault();

        var stores = services
            .Where(d => !d.IsKeyedService && d.ImplementationInstance is ContextStore)
            .Select(d => ((ContextStore)d.ImplementationInstance!).Key)
            .ToHashSet();

        return services
            .Select(d => d.ServiceType)
            .Where(IsCommandHandlerService)
            .Select(type => type.GetGenericArguments()[0])
            .Where(command =>
                !command.ContainsGenericParameters &&
                typeof(IIdempotentCommandBase).IsAssignableFrom(command))
            .Distinct()
            .Where(command =>
                map is null ||
                command.IsDefined(typeof(NoTransactionAttribute), inherit: false) ||
                !stores.Contains(map.Find(command)))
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
