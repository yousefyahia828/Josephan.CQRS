using Josephan.CQRS.Idempotency.UnitTests.Integration;
using Josephan.CQRS.Idempotency.UnitTests.Support;
using Josephan.CQRS.Idempotency.Validation;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Validation;

public sealed class IdempotencyRegistrationValidatorTests : IDisposable
{
    private readonly ServiceCollection _services = new();
    private ServiceProvider? _provider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _provider?.Dispose();

    private Task Start()
    {
        _provider = _services.BuildServiceProvider();

        var validator = _provider
            .GetServices<IHostedService>()
            .OfType<IdempotencyRegistrationValidator>()
            .Single();

        return validator.StartingAsync(Ct);
    }

    private void AddIdempotentHandler()
        => _services.AddScoped(_ => Substitute.For<ICommandHandler<CreateOrderCommand, OrderResult>>());

    private void AddIdempotentVoidHandler()
        => _services.AddScoped(_ => Substitute.For<ICommandHandler<VoidCommand>>());

    private void AddPlainHandler()
        => _services.AddScoped(_ => Substitute.For<ICommandHandler<PingCommand, string>>());

    [Fact]
    public async Task IdempotentCommandWithoutTheBehavior_FailsAtStartup()
    {
        _services.AddIdempotency();
        _services.AddCQRS();
        AddIdempotentHandler();

        var exception = await Should.ThrowAsync<InvalidOperationException>(Start);

        exception.Message.ShouldContain(typeof(CreateOrderCommand).FullName!, Case.Sensitive);
        exception.Message.ShouldContain("AddIdempotencyBehavior", Case.Sensitive);
    }

    [Fact]
    public async Task ListsEveryCommandThatIsNotProtected()
    {
        _services.AddIdempotency();
        _services.AddCQRS();
        AddIdempotentHandler();
        AddIdempotentVoidHandler();
        AddPlainHandler();

        var exception = await Should.ThrowAsync<InvalidOperationException>(Start);

        exception.Message.ShouldContain(typeof(CreateOrderCommand).FullName!, Case.Sensitive);
        exception.Message.ShouldContain(typeof(VoidCommand).FullName!, Case.Sensitive);
        exception.Message.ShouldNotContain(typeof(PingCommand).FullName!, Case.Sensitive);
    }

    [Fact]
    public async Task WithTheBehaviorRegistered_StartsNormally()
    {
        _services.AddIdempotency();
        _services.AddCQRS(c => c.AddIdempotencyBehavior());
        AddIdempotentHandler();
        AddIdempotentVoidHandler();

        await Start();
    }

    [Fact]
    public async Task WithoutIdempotentCommands_StartsNormally()
    {
        _services.AddIdempotency();
        _services.AddCQRS();
        AddPlainHandler();

        await Start();
    }

    [Fact]
    public async Task WhenValidationIsDisabled_StartsNormally()
    {
        _services.AddIdempotency(b => b.Options.ValidateRegistration = false);
        _services.AddCQRS();
        AddIdempotentHandler();

        await Start();
    }

    [Fact]
    public async Task IdempotencyBeforeUnitOfWork_FailsAtStartup()
    {
        _services.AddIdempotency();
        _services.AddCQRS(c => c.AddIdempotencyBehavior().AddUnitOfWorkBehavior());

        var exception = await Should.ThrowAsync<InvalidOperationException>(Start);

        exception.Message.ShouldContain("AddUnitOfWorkBehavior", Case.Sensitive);
    }

    [Fact]
    public async Task UnitOfWorkBeforeIdempotency_StartsNormally()
    {
        _services.AddIdempotency();
        _services.AddCQRS(c => c.AddUnitOfWorkBehavior().AddIdempotencyBehavior());

        await Start();
    }
}
