using Josephan.CQRS.UnitOfWork;
using Npgsql;
using NSubstitute;
using System.Data.Common;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

[Collection(PostgreSqlCollection.Name)]
public sealed class SchemaProvisioningTests(PostgreSqlFixture fixture)
    : IAsyncDisposable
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

    private static ValueTask<ClaimResult> Claim(PostgreSqlIdempotencyStore store)
        => store.TryClaimAsync(
            new IdempotencyKey("Test.Command", Guid.NewGuid()),
            "fingerprint",
            TimeSpan.FromMinutes(1),
            Ct);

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
    public async Task Auto_CreatesTheSchemaAndTable_OnFirstUse()
    {
        var schema = NewSchema();
        await using var store = CreateStore(schema, SchemaProvisioning.Auto);

        (await TableExists(schema)).ShouldBeFalse();

        var result = await Claim(store);

        result.Status.ShouldBe(ClaimStatus.Claimed);
        (await TableExists(schema)).ShouldBeTrue();
    }

    [Fact]
    public async Task Auto_WorksWhenTheTableAlreadyExists()
    {
        var schema = NewSchema();
        await using var first = CreateStore(schema, SchemaProvisioning.Auto);
        await Claim(first);

        await using var second = CreateStore(schema, SchemaProvisioning.Auto);
        var result = await Claim(second);

        result.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task None_DoesNotCreateAnything_AndFailsWhenTheTableIsMissing()
    {
        var schema = NewSchema();
        await using var store = CreateStore(schema, SchemaProvisioning.None);

        await Should.ThrowAsync<PostgresException>(async () => await Claim(store));

        (await TableExists(schema)).ShouldBeFalse();
    }

    [Fact]
    public async Task None_WorksOnceTheExposedScriptWasRun()
    {
        var schema = NewSchema();
        var script = PostgreSqlIdempotencyScripts.GetCreateTableScript(schema, "keys");

        await using (var create = _dataSource.CreateCommand(script))
        {
            await create.ExecuteNonQueryAsync(Ct);
        }

        await using var store = CreateStore(schema, SchemaProvisioning.None);
        var result = await Claim(store);

        result.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task TheScript_CanRunMoreThanOnce()
    {
        var schema = NewSchema();
        var script = PostgreSqlIdempotencyScripts.GetCreateTableScript(schema, "keys");

        for (var run = 0; run < 2; run++)
        {
            await using var command = _dataSource.CreateCommand(script);
            await command.ExecuteNonQueryAsync(Ct);
        }

        (await TableExists(schema)).ShouldBeTrue();
    }

    [Fact]
    public async Task Auto_WhenManyStoresStartAtTheSameTime_AllSucceed()
    {
        var schema = NewSchema();

        var statuses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
            {
                await using var store = CreateStore(schema, SchemaProvisioning.Auto);
                return (await Claim(store)).Status;
            }, Ct)));

        statuses.ShouldAllBe(status => status == ClaimStatus.Claimed);
        (await TableExists(schema)).ShouldBeTrue();
    }
}
