using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Josephan.CQRS.Idempotency.Initialization;

/// <summary>
/// Prepares the store while the host starts, so the first request does not have to.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyInitializationService(IServiceScopeFactory scopeFactory) : IHostedLifecycleService
{
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        foreach (var store in PerContext.ContextStore.All(scope.ServiceProvider))
        {
            if (store is IIdempotencyStoreInitializer initializer)
            {
                await initializer.InitializeAsync(cancellationToken);
            }
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
