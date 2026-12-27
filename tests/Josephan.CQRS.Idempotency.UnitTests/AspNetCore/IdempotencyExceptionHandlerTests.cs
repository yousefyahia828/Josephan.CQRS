using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.AspNetCore;

public sealed class IdempotencyExceptionHandlerTests
{
    private static readonly IdempotencyKey Key = new("Orders.CreateOrder", Guid.NewGuid());

    private static async Task<(bool Handled, int Status, string Body)> Handle(Exception exception)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddIdempotencyExceptionHandler()
            .BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = provider };
        using var body = new MemoryStream();
        context.Response.Body = body;

        var handled = await provider.GetRequiredService<IExceptionHandler>()
            .TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        return (handled, context.Response.StatusCode, System.Text.Encoding.UTF8.GetString(body.ToArray()));
    }

    public static TheoryData<Exception, int> Mapped => new()
    {
        { new IdempotencyInProgressException(Key), 409 },
        { new IdempotencyClaimLostException(Key), 409 },
        { new IdempotencyKeyMismatchException(Key), 422 }
    };

    [Theory]
    [MemberData(nameof(Mapped))]
    public async Task Handler_Should_MapIdempotencyExceptions(Exception exception, int status)
    {
        var result = await Handle(exception);

        result.Handled.ShouldBeTrue();
        result.Status.ShouldBe(status);
        result.Body.ShouldNotContain(Key.CommandType, Case.Sensitive);
    }

    [Fact]
    public async Task Handler_Should_LeaveOtherExceptionsToTheNextHandler()
    {
        var result = await Handle(new InvalidOperationException("boom"));

        result.Handled.ShouldBeFalse();
        result.Body.ShouldBeEmpty();
    }

    [Fact]
    public void Registration_Should_AddTheHandlerOnce()
    {
        var services = new ServiceCollection()
            .AddIdempotencyExceptionHandler()
            .AddIdempotencyExceptionHandler();

        services.Count(d => d.ServiceType == typeof(IExceptionHandler)).ShouldBe(1);
    }
}
