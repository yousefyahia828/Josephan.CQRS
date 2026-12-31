using Josephan.CQRS.Idempotency.Cleanup;
using Josephan.CQRS.Idempotency.Initialization;
using Josephan.CQRS.Idempotency.Validation;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Josephan.CQRS.Idempotency.PerContext;

// What both AddIdempotency and a context store need, registered once.
internal sealed class IdempotencyServices
{
    public static void Ensure(IServiceCollection services)
    {
        if (services.Any(d => !d.IsKeyedService && d.ServiceType == typeof(IdempotencyServices)))
        {
            return;
        }

        services.AddSingleton<IdempotencyServices>();
        services.AddSingleton<IdempotencyRegistered>();
        services.TryAddSingleton(new IdempotencyOptions());
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<IdempotencyInitializationService>();
        services.AddHostedService<IdempotencyCleanupService>();
        services.AddHostedService(sp => new IdempotencyRegistrationValidator(
            services, sp.GetRequiredService<IdempotencyOptions>()));
        services.AddHostedService(sp => new IdempotencyNameValidator(
            services, sp.GetRequiredService<IdempotencyOptions>()));

        AddBehavior(services);
    }

    // Inside the unit of work if there is one, otherwise before every other behavior.
    private static void AddBehavior(IServiceCollection services)
    {
        var first = -1;
        var unitOfWork = -1;

        for (var index = 0; index < services.Count; index++)
        {
            if (services[index].ServiceType != typeof(IPipelineBehavior<,>))
            {
                continue;
            }

            if (first < 0)
            {
                first = index;
            }

            if (services[index].ImplementationType == typeof(RoutedUnitOfWorkBehavior<,>))
            {
                unitOfWork = index;
            }
        }

        var position = unitOfWork >= 0 ? unitOfWork + 1 : first >= 0 ? first : services.Count;

        services.Insert(
            position,
            ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), typeof(RoutedIdempotencyBehavior<,>)));
    }
}
