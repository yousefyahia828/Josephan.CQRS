using Josephan.CQRS.UnitOfWork.UnitTests.Persistence.Billing;
using Josephan.CQRS.UnitOfWork.UnitTests.Persistence.Orders;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Josephan.CQRS.UnitOfWork.UnitTests.Persistence
{
    public sealed class PersistenceTests
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task EachCommand_UsesTheUnitOfWorkOfItsContext()
        {
            var (provider, log) = Build(TwoContexts);

            await Send(provider, new CreateOrder());
            await Send(provider, new CreateInvoice());

            log.ShouldBe(["orders:commit", "billing:commit"]);
        }

        [Fact]
        public async Task OneContextWithoutSelector_TakesEveryCommand()
        {
            var (provider, log) = Build(services => services.AddCqrsPersistence("orders"));

            await Send(provider, new CreateInvoice());

            log.ShouldBe(["orders:commit"]);
        }

        [Fact]
        public async Task CommandWithoutContext_Throws()
        {
            var (provider, log) = Build(services =>
            {
                services.AddCqrsPersistence("orders", p => p.ForCommandsAssignableTo<CreateOrder>());
                services.AddCqrsPersistence("billing");
            });

            var exception = await Should.ThrowAsync<InvalidOperationException>(
                () => Send(provider, new CreateInvoice()));

            exception.Message.ShouldContain(nameof(CreateInvoice), Case.Sensitive);
            log.ShouldBeEmpty();
        }

        [Fact]
        public async Task CommandMatchingTwoContexts_Throws()
        {
            var (provider, log) = Build(services =>
            {
                services.AddCqrsPersistence("orders", p => p.ForCommandsAssignableTo<CreateOrder>());
                services.AddCqrsPersistence("billing", p => p.ForCommandsAssignableTo<CreateOrder>());
            });

            await Should.ThrowAsync<InvalidOperationException>(() => Send(provider, new CreateOrder()));

            log.ShouldBeEmpty();
        }

        [Fact]
        public async Task NamespaceSelector_MatchesWholeSegmentsOnly()
        {
            var (provider, _) = Build(services => services.AddCqrsPersistence(
                "orders",
                p => p.ForCommandsInNamespace("Josephan.CQRS.UnitOfWork.UnitTests.Persistence.Order")));

            await Should.ThrowAsync<InvalidOperationException>(() => Send(provider, new CreateOrder()));
        }

        [Fact]
        public async Task CallToAnotherContext_IsRejected()
        {
            var (provider, log) = Build(TwoContexts);

            await Should.ThrowAsync<InvalidOperationException>(
                () => Send(provider, new CreateOrder(Then: new CreateInvoice())));

            log.ShouldBe(["orders:rollback"]);
        }

        [Fact]
        public async Task NoTransactionCommand_DoesNotHideTheOuterContext()
        {
            var (provider, log) = Build(TwoContexts);

            await Should.ThrowAsync<InvalidOperationException>(
                () => Send(provider, new CreateOrder(Then: new Notify(new CreateInvoice()))));

            log.ShouldBe(["orders:rollback"]);
        }

        [Fact]
        public async Task NoTransactionCommand_OpensNoUnitOfWork()
        {
            var (provider, log) = Build(TwoContexts);

            await Send(provider, new Notify());

            log.ShouldBeEmpty();
        }

        [Fact]
        public void OldBehaviorRegistrationBefore_Throws()
        {
            var services = new ServiceCollection();
            services.AddCQRS(cqrs => cqrs.AddUnitOfWorkBehavior());

            Should.Throw<InvalidOperationException>(() => services.AddCqrsPersistence("orders"));
        }

        private static void TwoContexts(IServiceCollection services)
        {
            const string root = "Josephan.CQRS.UnitOfWork.UnitTests.Persistence";

            services.AddCqrsPersistence("orders", p => p.ForCommandsInNamespace(root + ".Orders"));
            services.AddCqrsPersistence("billing", p => p.ForCommandsInNamespace(root + ".Billing"));
        }

        private static (ServiceProvider, List<string>) Build(Action<IServiceCollection> configure)
        {
            var services = new ServiceCollection();
            var log = new List<string>();

            foreach (var key in new[] { "orders", "billing" })
            {
                services.AddKeyedScoped<IUnitOfWork>(key, (_, _) => new RecordingUnitOfWork(key, log));
            }

            services.AddScoped<ICommandHandler<CreateOrder, string>, CreateOrderHandler>();
            services.AddScoped<ICommandHandler<CreateInvoice, string>, CreateInvoiceHandler>();
            services.AddScoped<ICommandHandler<Notify, string>, NotifyHandler>();
            services.AddCQRS(_ => { });
            configure(services);

            return (services.BuildServiceProvider(), log);
        }

        private static async Task Send(ServiceProvider provider, ICommand<string> command)
        {
            await using var scope = provider.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            await sender.Send(command, Ct);
        }

        private sealed class RecordingUnitOfWork(string name, List<string> log)
            : IUnitOfWork, IUnitOfWorkTransaction
        {
            public bool IsOwner => true;

            public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
                => Task.FromResult<IUnitOfWorkTransaction>(this);

            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                log.Add(name + ":commit");
                return Task.CompletedTask;
            }

            public Task RollbackAsync(CancellationToken cancellationToken = default)
            {
                log.Add(name + ":rollback");
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    [NoTransaction]
    public sealed record Notify(ICommand<string>? Then = null) : ICommand<string>;

    public sealed class NotifyHandler(ISender sender) : ICommandHandler<Notify, string>
    {
        public async Task<string> Handle(Notify command, CancellationToken cancellationToken)
            => command.Then is null ? "sent" : await sender.Send(command.Then, cancellationToken);
    }
}

namespace Josephan.CQRS.UnitOfWork.UnitTests.Persistence.Orders
{
    public sealed record CreateOrder(ICommand<string>? Then = null) : ICommand<string>;

    public sealed class CreateOrderHandler(ISender sender) : ICommandHandler<CreateOrder, string>
    {
        public async Task<string> Handle(CreateOrder command, CancellationToken cancellationToken)
            => command.Then is null ? "created" : await sender.Send(command.Then, cancellationToken);
    }
}

namespace Josephan.CQRS.UnitOfWork.UnitTests.Persistence.Billing
{
    public sealed record CreateInvoice : ICommand<string>;

    public sealed class CreateInvoiceHandler : ICommandHandler<CreateInvoice, string>
    {
        public Task<string> Handle(CreateInvoice command, CancellationToken cancellationToken)
            => Task.FromResult("created");
    }
}
