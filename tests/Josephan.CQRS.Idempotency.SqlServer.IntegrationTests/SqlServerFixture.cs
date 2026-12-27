using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Josephan.CQRS.Idempotency.SqlServer.IntegrationTests;

/// <summary>
/// Uses the server in IDEMPOTENCY_TEST_SQLSERVER when set, and a container otherwise.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "IDEMPOTENCY_TEST_SQLSERVER";
    public const string ImageVariable = "IDEMPOTENCY_TEST_SQLSERVER_IMAGE";
    public const string DefaultImage = "mcr.microsoft.com/mssql/server:2022-latest";
    public const string TestSchema = "idempotency_tests";

    private MsSqlContainer? _container;
    private bool _external;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable(ConnectionStringVariable);

        if (!string.IsNullOrWhiteSpace(external))
        {
            _external = true;
            ConnectionString = external;
            return;
        }

        var image = Environment.GetEnvironmentVariable(ImageVariable);
        _container = new MsSqlBuilder(string.IsNullOrWhiteSpace(image) ? DefaultImage : image).Build();
        await _container.StartAsync(TestContext.Current.CancellationToken);
        ConnectionString = _container.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }

        if (_external)
        {
            await DropSchemaAsync(TestSchema);
        }
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    public Task DropSchemaAsync(string schema)
        => ExecuteAsync($"""
            DECLARE @sql nvarchar(max) = N'';
            SELECT @sql += N'DROP TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';'
            FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = N'{schema}';
            EXEC(@sql);
            IF SCHEMA_ID(N'{schema}') IS NOT NULL EXEC(N'DROP SCHEMA [{schema}]');
            """);
}
