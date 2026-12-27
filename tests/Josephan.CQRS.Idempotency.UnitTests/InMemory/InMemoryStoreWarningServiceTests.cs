using Josephan.CQRS.Idempotency.InMemory;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Josephan.CQRS.Idempotency.UnitTests.InMemory;

public class InMemoryStoreWarningServiceTests
{
    [Fact]
    public async Task Start_LogsTheWarningOnce()
    {
        var logger = Substitute.For<ILogger<InMemoryStoreWarningService>>();
        var service = new InMemoryStoreWarningService(logger);

        await service.StartAsync(TestContext.Current.CancellationToken);

        logger.Received(1).Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Any<Arg.AnyType>(),
            null,
            Arg.Any<Func<Arg.AnyType, Exception?, string>>());
    }

    [Fact]
    public async Task Start_WithoutLogger_DoesNotThrow()
    {
        var service = new InMemoryStoreWarningService();

        await service.StartAsync(TestContext.Current.CancellationToken);
        await service.StopAsync(TestContext.Current.CancellationToken);
    }
}
