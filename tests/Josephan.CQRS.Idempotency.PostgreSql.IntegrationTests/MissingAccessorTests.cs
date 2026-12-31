using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

public sealed class MissingAccessorTests
{
    [Fact]
    public async Task FallbackStore_WithoutAnAccessor_SaysWhatToDo()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UsePostgresFallback("Host=localhost;Database=none"));

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var exception = Should.Throw<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IIdempotencyStore>());

        exception.Message.ShouldContain("UsePostgresIdempotency", Case.Sensitive);
    }
}
