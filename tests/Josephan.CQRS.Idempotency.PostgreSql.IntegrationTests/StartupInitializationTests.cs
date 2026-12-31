using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using NSubstitute;
using Shouldly;
using System.Data.Common;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

[Collection(PostgreSqlCollection.Name)]
public sealed class StartupInitializationTests(PostgreSqlFixture fixture) : IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
    private readonly List<string> _schemas = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string NewSchema()
    {
        var schema = "idem_" + Guid.NewGuid().ToString("N")[..16];
        _schemas.Add(schema);
        return schema;
    }

    private PostgreSqlIdempotencyStore CreateStore(string schema, SchemaProvisioning provisioning)
    {
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();

        transactionAccessor.CurrentTransaction.Returns((DbTransaction?)null);

        return new(
                transactionAccessor,
                _dataSource,
                new PostgreSqlIdempotencyOptions
                {
                    Schema = schema,
                    TableName = "keys",
                    SchemaProvisioning = provisioning
                },
                TimeProvider.System,
                ownsDataSource: false);
    }

    private async Task<bool> TableExists(string schema)
    {
        await using var command = _dataSource.CreateCommand("SELECT to_regclass(@name)::text");
        command.Parameters.AddWithValue("name", $"\"{schema}\".\"keys\"");

        return await command.ExecuteScalarAsync(Ct) is string;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var schema in _schemas)
        {
            await using var command = _dataSource.CreateCommand($"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE");
            await command.ExecuteNonQueryAsync(Ct);
        }

        await _dataSource.DisposeAsync();
    }

    [Fact]
    public async Task Initialize_WithAuto_CreatesTheTable_WithoutAnyRequest()
    {
        var schema = NewSchema();
        await using var store = CreateStore(schema, SchemaProvisioning.Auto);

        await store.InitializeAsync(Ct);

        (await TableExists(schema)).ShouldBeTrue();
    }

    [Fact]
    public async Task Initialize_WithNone_DoesNotTouchTheDatabase()
    {
        var schema = NewSchema();
        await using var store = CreateStore(schema, SchemaProvisioning.None);

        await store.InitializeAsync(Ct);

        (await TableExists(schema)).ShouldBeFalse();
    }

    [Fact]
    public async Task Initialize_CanRunMoreThanOnce_AndTheStoreStillWorks()
    {
        var schema = NewSchema();
        await using var store = CreateStore(schema, SchemaProvisioning.Auto);

        await store.InitializeAsync(Ct);
        await store.InitializeAsync(Ct);

        var result = await store.TryClaimAsync(
            new IdempotencyKey("Test.Command", Guid.NewGuid()),
            "fingerprint",
            TimeSpan.FromMinutes(1),
            Ct);

        result.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task WhenTheHostStarts_TheTableIsCreated_BeforeTheFirstRequest()
    {
        var schema = NewSchema();
        var services = new ServiceCollection();
        services.AddSingleton(CreateTransactionAccessor());
        services.AddIdempotency(b => b.UsePostgresFallback(fixture.ConnectionString, o =>
        {
            o.Schema = schema;
            o.TableName = "keys";
        }));

        await using var provider = services.BuildServiceProvider();

        (await TableExists(schema)).ShouldBeFalse();

        // What the host does before it starts accepting requests.
        foreach (var service in provider.GetServices<IHostedService>().OfType<IHostedLifecycleService>())
        {
            await service.StartingAsync(Ct);
        }

        (await TableExists(schema)).ShouldBeTrue();
    }

    private static IDbTransactionAccessor CreateTransactionAccessor()
    {
        return Substitute.For<IDbTransactionAccessor>();
    }
}
