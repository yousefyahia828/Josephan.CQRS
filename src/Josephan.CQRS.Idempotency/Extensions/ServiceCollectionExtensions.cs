using System.Diagnostics;
using Josephan.CQRS.Idempotency.Cleanup;
using Josephan.CQRS.Idempotency.Initialization;
using Josephan.CQRS.Idempotency.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Extension methods for registering idempotency services.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class IdempotencyServiceCollectionExtensions
{
    /// <summary>
    /// Adds idempotency services. The in-memory store is used unless another store is chosen in <paramref name="configure"/>.
    /// </summary>
    /// <remarks>
    /// Also call <c>AddIdempotencyBehavior()</c> inside <c>AddCQRS</c> to enable the pipeline behavior.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Chooses the store and serializer and sets the options.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="InvalidOperationException">
    /// Idempotency was already added, or <see cref="IIdempotencyStore"/> or <see cref="IIdempotencySerializer"/>
    /// was registered outside this method.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">An option is zero or negative.</exception>
    public static IServiceCollection AddIdempotency(
        this IServiceCollection services,
        Action<IdempotencyBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        EnsureNotRegistered(services);

        var builder = new IdempotencyBuilder(services);

        configure?.Invoke(builder);
        builder.ApplyDefaults();

        Validate(builder.Options);

        services.AddSingleton(builder.Options);
        services.AddHostedService<IdempotencyInitializationService>();
        services.AddHostedService<IdempotencyCleanupService>();
        services.AddHostedService(sp => new IdempotencyRegistrationValidator(services, sp.GetRequiredService<IdempotencyOptions>()));
        services.AddHostedService(sp => new IdempotencyNameValidator(services, sp.GetRequiredService<IdempotencyOptions>()));
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }

    private static void EnsureNotRegistered(IServiceCollection services)
    {
        if (services.Any(d => d.ServiceType == typeof(IdempotencyOptions)))
        {
            throw new InvalidOperationException(
                "AddIdempotency was already called. Call it once and configure everything in its callback.");
        }

        if (services.Any(d => d.ServiceType == typeof(IIdempotencyStore)))
        {
            throw new InvalidOperationException(
                "IIdempotencyStore is already registered. Register stores only through AddIdempotency(b => b.UseStore(...)).");
        }

        if (services.Any(d => d.ServiceType == typeof(IIdempotencySerializer)))
        {
            throw new InvalidOperationException(
                "IIdempotencySerializer is already registered. Register serializers only through AddIdempotency(b => b.UseSerializer(...)).");
        }
    }

    private static void Validate(IdempotencyOptions options)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.Lease, TimeSpan.Zero, nameof(options.Lease));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.Retention, TimeSpan.Zero, nameof(options.Retention));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(options.CleanupInterval, TimeSpan.Zero, nameof(options.CleanupInterval));
    }
}
