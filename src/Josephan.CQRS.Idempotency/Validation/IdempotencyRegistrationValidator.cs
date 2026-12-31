using Josephan.CQRS.UnitOfWork;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Josephan.CQRS.Idempotency.Validation;

/// <summary>
/// Fails host startup when an idempotent command has no idempotency behavior in front of its handler.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyRegistrationValidator(
    IServiceCollection services,
    IdempotencyOptions options,
    IUnitOfWorkContexts? contexts) : IHostedLifecycleService
{
    private const int MaxListed = 10;

    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!options.ValidateRegistration)
        {
            return Task.CompletedTask;
        }

        IReadOnlyList<Type> unprotected;

        try
        {
            unprotected = IdempotencyRegistrationCheck.FindCommandsWithoutStore(services, contexts);
        }
        catch (InvalidOperationException exception)
        {
            // A command that matches no context, or several.
            return Task.FromException(exception);
        }

        if (unprotected.Count == 0)
        {
            return Task.CompletedTask;
        }

        var listed = string.Join(", ", unprotected.Take(MaxListed).Select(type => type.FullName ?? type.Name));
        var more = unprotected.Count > MaxListed
            ? $" and {unprotected.Count - MaxListed} more"
            : string.Empty;

        return Task.FromException(new InvalidOperationException(
            $"These commands implement IIdempotentCommand but have no idempotency store: {listed}{more}. " +
            "Add one to their context with UsePostgresIdempotency or UseSqlServerIdempotency, " +
            "or add a fallback with AddIdempotency(...), " +
            "or set IdempotencyOptions.ValidateRegistration to false to skip this check."));
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
