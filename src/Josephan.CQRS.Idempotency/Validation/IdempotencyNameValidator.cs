using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Josephan.CQRS.Idempotency.Validation;

/// <summary>
/// Fails host startup when an idempotency name is invalid or used by more than one command.
/// </summary>
internal sealed class IdempotencyNameValidator(
    IServiceCollection services,
    IdempotencyOptions options) : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!options.ValidateRegistration)
        {
            return Task.CompletedTask;
        }

        var duplicates = services
            .Select(d => d.ServiceType)
            .Where(IsCommandHandlerService)
            .Select(type => type.GetGenericArguments()[0])
            .Where(command =>
                !command.ContainsGenericParameters &&
                typeof(IIdempotentCommandBase).IsAssignableFrom(command))
            .Distinct()
            .GroupBy(IdempotencyName.Of, StringComparer.OrdinalIgnoreCase)
            .Where(group =>
                group.Count() > 1 &&
                group.Any(command => command.IsDefined(typeof(IdempotencyNameAttribute), inherit: false)))
            .Select(group => $"'{group.Key}' ({string.Join(", ", group.Select(command => command.FullName))})")
            .ToList();

        if (duplicates.Count == 0)
        {
            return Task.CompletedTask;
        }

        return Task.FromException(new InvalidOperationException(
            $"Idempotency names must be unique: {string.Join("; ", duplicates)}."));
    }

    private static bool IsCommandHandlerService(Type type)
        => type.IsGenericType &&
           (type.GetGenericTypeDefinition() == typeof(ICommandHandler<>) ||
            type.GetGenericTypeDefinition() == typeof(ICommandHandler<,>));

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
