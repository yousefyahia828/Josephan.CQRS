using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.Validation;

/// <summary>
/// Fails host startup when an idempotent command has no idempotency behavior in front of its handler.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyRegistrationValidator(
    IServiceCollection services,
    IdempotencyOptions options) : IHostedLifecycleService
{
    private const int MaxListed = 10;

    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!options.ValidateRegistration)
        {
            return Task.CompletedTask;
        }

        if (IsBehaviorOrderReversed(services))
        {
            return Task.FromException(new InvalidOperationException(
                "The idempotency behavior is registered before the unit of work behavior. " +
                "Call AddUnitOfWorkBehavior() before AddIdempotencyBehavior() inside AddCQRS(...)."));
        }

        var unprotected = IdempotencyRegistrationCheck.FindUnprotectedCommands(services);

        if (unprotected.Count == 0)
        {
            return Task.CompletedTask;
        }

        var listed = string.Join(", ", unprotected.Take(MaxListed).Select(type => type.FullName ?? type.Name));
        var more = unprotected.Count > MaxListed
            ? $" and {unprotected.Count - MaxListed} more"
            : string.Empty;

        return Task.FromException(new InvalidOperationException(
            $"These commands implement IIdempotentCommand but the idempotency behavior is not registered, " +
            $"so they would run on every call: {listed}{more}. " +
            "Call AddIdempotencyBehavior() inside AddCQRS(...), " +
            "or set IdempotencyOptions.ValidateRegistration to false to skip this check."));
    }

    private static bool IsBehaviorOrderReversed(IServiceCollection services)
    {
        var behaviors = services
            .Where(d => d.ServiceType == typeof(IPipelineBehavior<,>))
            .Select(d => d.ImplementationType)
            .ToList();

        var unitOfWork = behaviors.IndexOf(typeof(UnitOfWorkBehavior<,>));
        var idempotency = behaviors.IndexOf(typeof(IdempotencyBehavior<,>));

        return unitOfWork >= 0 && idempotency >= 0 && idempotency < unitOfWork;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
