using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

/// <summary>
/// Tests that do not need a database: registration, validation and the exposed script.
/// </summary>
public class PostgreSqlRegistrationTests
{
    private const string ConnectionString = "Host=localhost;Database=unused;Username=unused;Password=unused";

    [Fact]
    public void UsePostgres_RegistersAScopedStoreThatCanBeCleanedUp()
    {
        var services = new ServiceCollection();
        services.AddSingleton(CreateTransactionAccessor());
        services.AddIdempotency(b => b.UsePostgresFallback(ConnectionString));
        using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<IIdempotencyStore>();

        store.ShouldBeOfType<PostgreSqlIdempotencyStore>();
        store.ShouldBeAssignableTo<IExpiredKeyRemover>();
        using var scope = provider.CreateScope();
        var scoped = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();
        scoped.ShouldNotBeSameAs(store);
        scope.ServiceProvider.GetRequiredService<IIdempotencyStore>().ShouldBeSameAs(scoped);
    }

    [Fact]
    public void UsePostgres_WithADataSourceFactory_UsesTheStore()
    {
        using var dataSource = NpgsqlDataSource.Create(ConnectionString);
        var services = new ServiceCollection();
        services.AddSingleton(CreateTransactionAccessor());
        services.AddIdempotency(b => b.UsePostgresFallback(_ => dataSource));
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IIdempotencyStore>().ShouldBeOfType<PostgreSqlIdempotencyStore>();
    }

    [Fact]
    public void UsePostgres_DoesNotRegisterTheInMemoryStore()
    {
        var services = new ServiceCollection();
        services.AddSingleton(CreateTransactionAccessor());
        services.AddIdempotency(b => b.UsePostgresFallback(ConnectionString));
        services.ShouldNotContain(d => d.ServiceType.Name == "InMemoryIdempotencyStore");
    }

    [Fact]
    public void ChoosingAnotherStoreAsWell_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<InvalidOperationException>(() => services.AddIdempotency(b => b.UsePostgresFallback(ConnectionString).UseInMemoryFallback()));
    }

    [Fact]
    public void EmptyConnectionString_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentException>(() => services.AddIdempotency(b => b.UsePostgresFallback(" ")));
    }

    [Theory]
    [InlineData("bad;name")]
    [InlineData("1schema")]
    [InlineData("with space")]
    [InlineData("quote\"d")]
    [InlineData("")]
    public void InvalidSchemaName_Throws(string schema)
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentException>(() => services.AddIdempotency(b => b.UsePostgresFallback(ConnectionString, o => o.Schema = schema)));
    }

    [Fact]
    public void TableNameLongerThan48Characters_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentException>(() => services.AddIdempotency(b => b.UsePostgresFallback(
                ConnectionString, o => o.TableName = new string('t', 49))));
    }

    [Fact]
    public void NonPositiveCleanupBatchSize_Throws()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentOutOfRangeException>(() => services.AddIdempotency(b => b.UsePostgresFallback(
                ConnectionString, o => o.CleanupBatchSize = 0)));
    }

    [Fact]
    public void Script_UsesTheQuotedNamesAndTheMatchingConstraintAndIndex()
    {
        var script = PostgreSqlIdempotencyScripts.GetCreateTableScript("my_schema", "my_table");

        script.ShouldContain("CREATE SCHEMA IF NOT EXISTS \"my_schema\"", Case.Sensitive);
        script.ShouldContain("CREATE TABLE IF NOT EXISTS \"my_schema\".\"my_table\"", Case.Sensitive);
        script.ShouldContain("\"pk_my_table\"", Case.Sensitive);
        script.ShouldContain("\"ix_my_table_expires_at\"", Case.Sensitive);
    }

    [Fact]
    public void Script_DefaultsToTheSharedSchema()
    {
        var script = PostgreSqlIdempotencyScripts.GetCreateTableScript();

        script.ShouldContain("\"cqrs\".\"idempotency_keys\"", Case.Sensitive);
    }

    [Fact]
    public void Script_RejectsInvalidIdentifiers()
    {
        Should.Throw<ArgumentException>(() => PostgreSqlIdempotencyScripts.GetCreateTableScript("bad;name"));
        Should.Throw<ArgumentException>(() => PostgreSqlIdempotencyScripts.GetCreateTableScript("cqrs", "bad name"));
    }

    private static IDbTransactionAccessor CreateTransactionAccessor()
    {
        return Substitute.For<IDbTransactionAccessor>();
    }
}
