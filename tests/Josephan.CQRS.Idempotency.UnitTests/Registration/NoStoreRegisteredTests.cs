using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Registration;

public sealed record ForgottenStoreCommand(Guid CommandId) : IIdempotentCommand<string>;

public sealed class NoStoreRegisteredTests
{
    [Fact]
    public async Task IdempotentCommand_WithoutAnyIdempotencyRegistration_Throws()
    {
        var handler = Substitute.For<ICommandHandler<ForgottenStoreCommand, string>>();
        var services = new ServiceCollection();
        services.AddScoped(_ => handler);
        services.AddCQRS();
        services.AddUnitOfWork("main");

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => sender.Send(new ForgottenStoreCommand(Guid.NewGuid()), TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("no idempotency store", Case.Sensitive);
        handler.ReceivedCalls().ShouldBeEmpty();
    }
}
