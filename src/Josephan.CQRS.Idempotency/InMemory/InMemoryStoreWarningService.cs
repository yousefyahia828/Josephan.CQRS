using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.InMemory;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class InMemoryStoreWarningService(
    ILogger<InMemoryStoreWarningService>? logger = null) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        logger?.LogWarning(
            "Josephan.CQRS.Idempotency is using the in-memory store. Keys live in this process only: " +
            "they are lost on restart and are not shared between instances. " +
            "Use a distributed store when running more than one instance.");

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
