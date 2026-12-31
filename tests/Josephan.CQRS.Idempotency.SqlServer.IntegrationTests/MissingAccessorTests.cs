using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.Idempotency.SqlServer.IntegrationTests;

public sealed class MissingAccessorTests
{
    [Fact]
    public async Task FallbackStore_WithoutAnAccessor_SaysWhatToDo()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseSqlServerFallback("Server=localhost;Database=none;TrustServerCertificate=true"));

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var exception = Should.Throw<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IIdempotencyStore>());

        exception.Message.ShouldContain("UseSqlServerIdempotency", Case.Sensitive);
    }
}
