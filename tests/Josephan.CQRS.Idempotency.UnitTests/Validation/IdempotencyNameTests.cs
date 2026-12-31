using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Validation;

[IdempotencyName("tests.named")]
public sealed record NamedCommand(Guid CommandId) : IIdempotentCommand<string>;

[IdempotencyName("tests.named")]
public sealed record RenamedCommand(Guid CommandId) : IIdempotentCommand<string>;

[IdempotencyName(" ")]
public sealed record BlankNameCommand(Guid CommandId) : IIdempotentCommand<string>;

public sealed record UnnamedCommand(Guid CommandId) : IIdempotentCommand<string>;

public sealed class IdempotencyNameTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Name_ComesFromTheAttribute_OrTheFullTypeName()
    {
        IdempotencyName.Of(typeof(NamedCommand)).ShouldBe("tests.named");
        IdempotencyName.Of(typeof(UnnamedCommand)).ShouldBe(typeof(UnnamedCommand).FullName);
    }

    [Fact]
    public void BlankName_Throws()
        => Should.Throw<InvalidOperationException>(() => IdempotencyName.Of(typeof(BlankNameCommand)));

    [Fact]
    public async Task DuplicateNames_FailAtStartup()
    {
        var services = new ServiceCollection();
        services.AddIdempotency();
        services.AddScoped(_ => Substitute.For<ICommandHandler<NamedCommand, string>>());
        services.AddScoped(_ => Substitute.For<ICommandHandler<RenamedCommand, string>>());

        await using var provider = services.BuildServiceProvider();
        var validator = provider.GetServices<IHostedService>().OfType<IdempotencyNameValidator>().Single();

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => validator.StartingAsync(Ct));

        exception.Message.ShouldContain("tests.named", Case.Sensitive);
    }

    [Fact]
    public async Task RenamedCommandWithTheSameName_ReplaysTheStoredResponse()
    {
        var services = new ServiceCollection();
        services.AddIdempotency(b => b.UseInMemoryFallback());

        await using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IIdempotencyStore>();
        var serializer = provider.GetRequiredService<IIdempotencySerializer>();
        var options = provider.GetRequiredService<IdempotencyOptions>();
        var id = Guid.NewGuid();

        var before = new IdempotencyBehavior<NamedCommand, string>(store, serializer, options);
        await before.Handle(new NamedCommand(id), (_, _) => Task.FromResult("first"), Ct);

        var after = new IdempotencyBehavior<RenamedCommand, string>(store, serializer, options);
        var response = await after.Handle(new RenamedCommand(id), (_, _) => Task.FromResult("second"), Ct);

        response.ShouldBe("first");
    }
}
