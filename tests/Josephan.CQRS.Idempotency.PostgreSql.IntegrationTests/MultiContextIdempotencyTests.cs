using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

[Collection(PostgreSqlCollection.Name)]
public sealed class MultiContextIdempotencyTests(PostgreSqlFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EachContext_RunsItsCommandOnce()
    {
        await using var provider = await Build();
        var order = new PlaceUniqueOrder(Guid.NewGuid(), "order");
        var invoice = new IssueUniqueInvoice(Guid.NewGuid(), "invoice");

        await Send(provider, order);
        await Send(provider, order);
        await Send(provider, invoice);
        await Send(provider, invoice);

        (await Read<OrderingDb>(provider)).ShouldBe(["order"]);
        (await Read<InvoicingDb>(provider)).ShouldBe(["invoice"]);
    }

    [Fact]
    public async Task FailedCommand_CanBeRetried()
    {
        await using var provider = await Build();
        var id = Guid.NewGuid();

        await Should.ThrowAsync<ApplicationException>(
            () => Send(provider, new PlaceUniqueOrder(id, "fail-once")));
        await Send(provider, new PlaceUniqueOrder(id, "fail-once"));

        (await Read<OrderingDb>(provider)).ShouldBe(["fail-once"]);
    }

    private async Task<ServiceProvider> Build()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        string For(string name) => new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = $"{name}_{suffix}",
            Pooling = false
        }.ConnectionString;

        var ordering = For("ordering");
        var invoicing = For("invoicing");

        var services = new ServiceCollection();
        services.AddSingleton<Attempts>();
        services.AddDbContext<OrderingDb>(o => o.UseNpgsql(ordering));
        services.AddDbContext<InvoicingDb>(o => o.UseNpgsql(invoicing));
        services.AddScoped<ICommandHandler<PlaceUniqueOrder, string>, PlaceUniqueOrderHandler>();
        services.AddScoped<ICommandHandler<IssueUniqueInvoice, string>, IssueUniqueInvoiceHandler>();
        services.AddCQRS(_ => { });
        services.AddEntityFrameworkUnitOfWork<OrderingDb>(u => u
            .ForCommandsAssignableTo<PlaceUniqueOrder>()
            .UsePostgresIdempotency(ordering));
        services.AddEntityFrameworkUnitOfWork<InvoicingDb>(u => u
            .ForCommandsAssignableTo<IssueUniqueInvoice>()
            .UsePostgresIdempotency(invoicing));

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

public sealed record PlaceUniqueOrder(Guid CommandId, string Name) : IIdempotentCommand<string>;

public sealed record IssueUniqueInvoice(Guid CommandId, string Name) : IIdempotentCommand<string>;

public sealed class Attempts
{
    public int Count { get; set; }
}

public sealed class PlaceUniqueOrderHandler(OrderingDb db, IServiceProvider services)
    : ICommandHandler<PlaceUniqueOrder, string>
{
    public Task<string> Handle(PlaceUniqueOrder command, CancellationToken cancellationToken)
    {
        db.Rows.Add(new ShopRow { Name = command.Name });

        var attempts = services.GetRequiredService<Attempts>();

        return command.Name == "fail-once" && attempts.Count++ == 0
            ? throw new ApplicationException("First attempt fails")
            : Task.FromResult(command.Name);
    }
}

public sealed class IssueUniqueInvoiceHandler(InvoicingDb db) : ICommandHandler<IssueUniqueInvoice, string>
{
    public Task<string> Handle(IssueUniqueInvoice command, CancellationToken cancellationToken)
    {
        db.Rows.Add(new ShopRow { Name = command.Name });
        return Task.FromResult(command.Name);
    }
}
