using Josephan.CQRS.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

public sealed record PlaceOrderCommand(Guid CommandId, string Name) : IIdempotentCommand<Guid>;

public sealed class UowOrder
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class OrdersContext(DbContextOptions<OrdersContext> options) : DbContext(options)
{
    public DbSet<UowOrder> Orders => Set<UowOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.Entity<UowOrder>(order =>
        {
            order.ToTable("uow_orders", PostgreSqlFixture.TestSchema);
            order.Property(o => o.Id).HasColumnName("id");
            order.Property(o => o.Name).HasColumnName("name");
        });
}

public sealed class HandlerProbe
{
    public int Runs { get; set; }
    public bool Fail { get; set; }
}

public sealed class PlaceOrderHandler(OrdersContext context, HandlerProbe probe)
    : ICommandHandler<PlaceOrderCommand, Guid>
{
    public Task<Guid> Handle(PlaceOrderCommand command, CancellationToken ct)
    {
        probe.Runs++;
        var order = new UowOrder { Id = Guid.NewGuid(), Name = command.Name };

        // No SaveChanges: the unit of work does it before committing.
        context.Orders.Add(order);

        return probe.Fail
            ? Task.FromException<Guid>(new InvalidOperationException("handler"))
            : Task.FromResult(order.Id);
    }
}

[Collection(PostgreSqlCollection.Name)]
public sealed class EfCoreUnitOfWorkTests(PostgreSqlFixture fixture) : IAsyncLifetime
{
    private NpgsqlDataSource _dataSource = null!;
    private ServiceProvider _provider = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HandlerProbe Probe => _provider.GetRequiredService<HandlerProbe>();

    public async ValueTask InitializeAsync()
    {
        _dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);

        // The deferred constraint lets a test make the commit itself fail.
        await using (var command = _dataSource.CreateCommand($"""
            CREATE SCHEMA IF NOT EXISTS {PostgreSqlFixture.TestSchema};
            CREATE TABLE IF NOT EXISTS {PostgreSqlFixture.TestSchema}.uow_orders (
                id uuid PRIMARY KEY,
                name text NOT NULL UNIQUE DEFERRABLE INITIALLY DEFERRED);
            """))
        {
            await command.ExecuteNonQueryAsync(Ct);
        }

        var services = new ServiceCollection();
        services.AddSingleton<HandlerProbe>();
        services.AddDbContext<OrdersContext>(o => o.UseNpgsql(_dataSource));
        services.AddEntityFrameworkUnitOfWork<OrdersContext>();
        services.AddIdempotency(b => b.UsePostgres(
            _ => _dataSource, o => o.Schema = PostgreSqlFixture.TestSchema));
        services.AddCQRS(c =>
        {
            c.AddHandlersFromAssemblies(typeof(EfCoreUnitOfWorkTests).Assembly);
            c.AddUnitOfWorkBehavior();
            c.AddIdempotencyBehavior();
        });

        _provider = services.BuildServiceProvider(validateScopes: true);
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _dataSource.DisposeAsync();
    }

    private static PlaceOrderCommand NewCommand()
        => new(Guid.NewGuid(), Guid.NewGuid().ToString("N"));

    private async Task<Guid> Send(PlaceOrderCommand command)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    private async Task<int> CountOrders(string name)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OrdersContext>()
            .Orders.CountAsync(o => o.Name == name, Ct);
    }

    [Fact]
    public async Task Success_CommitsOnce_AndReplaysTheResponse()
    {
        var command = NewCommand();

        var first = await Send(command);
        var second = await Send(command);

        second.ShouldBe(first);
        Probe.Runs.ShouldBe(1);
        (await CountOrders(command.Name)).ShouldBe(1);
    }

    [Fact]
    public async Task HandlerFailure_RollsBack_AndReleasesTheKey()
    {
        var command = NewCommand();
        Probe.Fail = true;

        await Should.ThrowAsync<InvalidOperationException>(() => Send(command));
        (await CountOrders(command.Name)).ShouldBe(0);

        Probe.Fail = false;
        await Send(command);

        (await CountOrders(command.Name)).ShouldBe(1);
    }

    [Fact]
    public async Task CommitFailure_ReleasesTheKey()
    {
        var command = NewCommand();

        await using (var insert = _dataSource.CreateCommand(
            $"INSERT INTO {PostgreSqlFixture.TestSchema}.uow_orders (id, name) VALUES (gen_random_uuid(), @name)"))
        {
            insert.Parameters.AddWithValue("name", command.Name);
            await insert.ExecuteNonQueryAsync(Ct);
        }

        await Should.ThrowAsync<Exception>(() => Send(command));
        await Should.ThrowAsync<Exception>(() => Send(command));

        // It ran twice, so the key did not stay claimed or completed.
        Probe.Runs.ShouldBe(2);
        (await CountOrders(command.Name)).ShouldBe(1);
    }

    [Fact]
    public async Task ExternalTransactionRolledBack_LeavesTheKeyClaimedUntilTheLeaseExpires()
    {
        var command = NewCommand();

        await using (var scope = _provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OrdersContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Ct);

            await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
            await context.SaveChangesAsync(Ct);
            await transaction.RollbackAsync(Ct);
        }

        (await CountOrders(command.Name)).ShouldBe(0);
        await Should.ThrowAsync<IdempotencyInProgressException>(() => Send(command));
    }
}
