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
        services.TryAddSingleton(new IdempotencyOptions());
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<IdempotencyInitializationService>();
        services.AddHostedService<IdempotencyCleanupService>();
        services.AddHostedService(sp => new IdempotencyRegistrationValidator(
            services, sp.GetRequiredService<IdempotencyOptions>(), sp.GetService<IUnitOfWorkContexts>()));
        services.AddHostedService(sp => new IdempotencyNameValidator(
            services, sp.GetRequiredService<IdempotencyOptions>()));

        services.AddIdempotencyBehaviorInsideUnitOfWork(typeof(RoutedIdempotencyBehavior<,>));
    }
}
