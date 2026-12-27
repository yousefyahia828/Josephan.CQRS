using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Josephan.CQRS.UnitTests.Support;

namespace Josephan.CQRS.UnitTests.Registration;

public sealed class RegistrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(typeof(ISender))]
    [InlineData(typeof(ICommandSender))]
    [InlineData(typeof(IQuerySender))]
    [InlineData(typeof(INotificationPublisher))]
    public void AddCQRS_Should_RegisterCoreServicesOnce(Type serviceType)
    {
        var services = new ServiceCollection();

        services.AddCQRS();
        services.AddCQRS();

        services.Count(d => d.ServiceType == serviceType).ShouldBe(1);
    }

    [Theory]
    [InlineData(typeof(ICommandHandler<PingCommand>))]
    [InlineData(typeof(ICommandHandler<EchoCommand, string>))]
    [InlineData(typeof(IQueryHandler<EchoQuery, string>))]
    [InlineData(typeof(INotificationHandler<OrderPlaced>))]
    public void AddHandlersFromAssemblies_Should_RegisterHandlers(Type serviceType)
    {
        using var host = new TestHost();

        host.Services.GetService(serviceType).ShouldNotBeNull();
    }

    [Fact]
    public void AddBehavior_Should_RegisterAnOpenGenericBehavior()
    {
        using var host = new TestHost(cqrs => cqrs.AddBehavior(typeof(FirstBehavior<,>)));

        host.Services.GetServices<IPipelineBehavior<PingCommand, Unit>>()
            .ShouldHaveSingleItem()
            .ShouldBeOfType<FirstBehavior<PingCommand, Unit>>();
    }

    [Fact]
    public void AddBehavior_Should_RegisterAClosedBehavior()
    {
        using var host = new TestHost(cqrs => cqrs.AddBehavior<EchoCommand, string, ShortCircuitBehavior>());

        host.Services.GetServices<IPipelineBehavior<EchoCommand, string>>()
            .ShouldHaveSingleItem()
            .ShouldBeOfType<ShortCircuitBehavior>();
    }

    [Theory]
    [InlineData(typeof(CommandBehavior<,>))]
    [InlineData(typeof(QueryBehavior<,>))]
    [InlineData(typeof(string))]
    public void AddBehavior_Should_RejectTypesThatAreNotGeneralBehaviors(Type behaviorType)
    {
        Should.Throw<InvalidPipelineBehaviorException>(
            () => new ServiceCollection().AddCQRS(cqrs => cqrs.AddBehavior(behaviorType)));
    }

    [Theory]
    [InlineData(typeof(FirstBehavior<,>))]
    [InlineData(typeof(QueryBehavior<,>))]
    public void AddCommandBehavior_Should_RejectOtherBehaviors(Type behaviorType)
    {
        Should.Throw<InvalidPipelineBehaviorException>(
            () => new ServiceCollection().AddCQRS(cqrs => cqrs.AddCommandBehavior(behaviorType)));
    }

    [Theory]
    [InlineData(typeof(FirstBehavior<,>))]
    [InlineData(typeof(CommandBehavior<,>))]
    public void AddQueryBehavior_Should_RejectOtherBehaviors(Type behaviorType)
    {
        Should.Throw<InvalidPipelineBehaviorException>(
            () => new ServiceCollection().AddCQRS(cqrs => cqrs.AddQueryBehavior(behaviorType)));
    }

    [Fact]
    public async Task AddCQRS_Should_KeepBehaviors_When_CalledTwiceForTheSameAssembly()
    {
        using var host = new TestHost(
            cqrs => cqrs.AddBehavior(typeof(FirstBehavior<,>)),
            services => services.AddCQRS(cqrs => cqrs.AddHandlersFromAssemblies(typeof(TestHost).Assembly)));

        await host.Sender.Send(new PingCommand(), TestContext.Current.CancellationToken);

        host.Recorder.Events.ShouldBe(new[] { "First before", "Handler", "First after" });
    }
}
