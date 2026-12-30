using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.Cleanup;

/// <summary>
/// Removes expired keys every <see cref="IdempotencyOptions.CleanupInterval"/> from stores that implement
/// <see cref="IExpiredKeyRemover"/>. It does nothing for other stores.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyCleanupService(
    IdempotencyOptions options,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<IdempotencyCleanupService>? logger = null) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.CleanupInterval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();

                var removers = PerContext.ContextStore.All(scope.ServiceProvider)
                    .OfType<IExpiredKeyRemover>()
                    .ToList();

                if (removers.Count == 0)
                {
                    logger?.LogDebug(
                        "The idempotency store does not implement IExpiredKeyRemover, so no cleanup is needed.");
                    return;
                }

                foreach (var remover in removers)
                {
                    try
                    {
                        var removed = await remover.RemoveExpiredAsync(stoppingToken);

                        if (removed > 0)
                        {
                            logger?.LogDebug("Removed {Count} expired idempotency keys.", removed);
                        }
                    }
                    catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                    {
                        // One database being down must not stop the cleanup of the others.
                        logger?.LogError(
                            exception,
                            "Removing expired idempotency keys failed. It will be tried again at the next interval.");
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger?.LogError(
                    exception,
                    "Removing expired idempotency keys failed. It will be tried again at the next interval.");
            }
        }
    }
}
