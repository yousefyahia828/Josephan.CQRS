using Josephan.CQRS.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

[Collection(PostgreSqlCollection.Name)]
public sealed class MultiContextPersistenceTests(PostgreSqlFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EachCommand_IsSavedByItsOwnContext()
    {
        await using var provider = await Build();

        await Send(provider, new PlaceShopOrder("order"));
        await Send(provider, new IssueShopInvoice("invoice"));

        (await Read<OrderingDb>(provider)).ShouldBe(["order"]);
        (await Read<InvoicingDb>(provider)).ShouldBe(["invoice"]);
    }

    [Fact]
    public async Task Failure_RollsBackOnlyItsOwnContext()
    {
        await using var provider = await Build();

        await Should.ThrowAsync<ApplicationException>(() => Send(provider, new PlaceShopOrder("lost", Fail: true)));
        await Send(provider, new IssueShopInvoice("kept"));

        (await Read<OrderingDb>(provider)).ShouldBeEmpty();
        (await Read<InvoicingDb>(provider)).ShouldBe(["kept"]);
    }

    [Fact]
    public async Task CallToAnotherContext_WritesNothing()
    {
        await using var provider = await Build();

        await Should.ThrowAsync<InvalidOperationException>(
            () => Send(provider, new PlaceShopOrder("outer", Invoice: true)));

        (await Read<OrderingDb>(provider)).ShouldBeEmpty();
        (await Read<InvoicingDb>(provider)).ShouldBeEmpty();
    }

    [Fact]
    public async Task UnkeyedAccessor_WithTwoContexts_Throws()
    {
        await using var provider = await Build();
        await using var scope = provider.CreateAsyncScope();

        var exception = Should.Throw<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IDbTransactionAccessor>());

        exception.Message.ShouldContain("several DbContexts", Case.Sensitive);
    }

    private async Task<ServiceProvider> Build()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        string For(string name) => new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = $"{name}_{suffix}",
            Pooling = false
        }.ConnectionString;

        var services = new ServiceCollection();
        services.AddDbContext<OrderingDb>(o => o.UseNpgsql(For("ordering")));
        services.AddDbContext<InvoicingDb>(o => o.UseNpgsql(For("invoicing")));
        services.AddScoped<ICommandHandler<PlaceShopOrder, string>, PlaceShopOrderHandler>();
        services.AddScoped<ICommandHandler<IssueShopInvoice, string>, IssueShopInvoiceHandler>();
        services.AddCQRS(_ => { });
        services.AddEntityFrameworkUnitOfWork<OrderingDb>(p => p.ForCommandsAssignableTo<PlaceShopOrder>());
        services.AddEntityFrameworkUnitOfWork<InvoicingDb>(p => p.ForCommandsAssignableTo<IssueShopInvoice>());

        var provider = services.BuildServiceProvider();

        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderingDb>().Database.EnsureCreatedAsync(Ct);
        await scope.ServiceProvider.GetRequiredService<InvoicingDb>().Database.EnsureCreatedAsync(Ct);

        return provider;
    }

    private static async Task Send(ServiceProvider provider, ICommand<string> command)
    {
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    private static async Task<List<string>> Read<TContext>(ServiceProvider provider)
        where TContext : DbContext
    {
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<TContext>()
            .Set<ShopRow>().Select(row => row.Name).ToListAsync(Ct);
    }
}

public sealed record PlaceShopOrder(string Name, bool Fail = false, bool Invoice = false) : ICommand<string>;

public sealed record IssueShopInvoice(string Name) : ICommand<string>;

public sealed class ShopRow
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public sealed class OrderingDb(DbContextOptions<OrderingDb> options) : DbContext(options)
{
    public DbSet<ShopRow> Rows => Set<ShopRow>();
}

public sealed class InvoicingDb(DbContextOptions<InvoicingDb> options) : DbContext(options)
{
    public DbSet<ShopRow> Rows => Set<ShopRow>();
}

public sealed class PlaceShopOrderHandler(
    OrderingDb db,
    ISender sender,
    [FromKeyedServices(typeof(OrderingDb))] IDbTransactionAccessor accessor)
    : ICommandHandler<PlaceShopOrder, string>
{
    public async Task<string> Handle(PlaceShopOrder command, CancellationToken cancellationToken)
    {
        // The keyed accessor must see the transaction of this context.
        accessor.CurrentTransaction.ShouldNotBeNull();

        db.Rows.Add(new ShopRow { Name = command.Name });

        if (command.Invoice)
        {
            await sender.Send(new IssueShopInvoice(command.Name), cancellationToken);
        }

        return command.Fail ? throw new ApplicationException("Order failed") : command.Name;
    }
}

public sealed class IssueShopInvoiceHandler(InvoicingDb db) : ICommandHandler<IssueShopInvoice, string>
{
    public Task<string> Handle(IssueShopInvoice command, CancellationToken cancellationToken)
    {
        db.Rows.Add(new ShopRow { Name = command.Name });
        return Task.FromResult(command.Name);
    }
}
