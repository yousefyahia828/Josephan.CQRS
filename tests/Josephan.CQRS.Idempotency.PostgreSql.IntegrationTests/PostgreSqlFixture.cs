using Npgsql;
using Testcontainers.PostgreSql;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

/// <summary>
/// Gives the tests a PostgreSQL database. It starts a container, unless the connection string of an existing
/// database is set in <see cref="ConnectionStringVariable"/>.
/// </summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "IDEMPOTENCY_TEST_POSTGRES";
    public const string ImageVariable = "IDEMPOTENCY_TEST_POSTGRES_IMAGE";
    public const string DefaultImage = "postgres:18.6-alpine";
    public const string TestSchema = "idempotency_tests";

    private PostgreSqlContainer? _container;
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

        _container = new PostgreSqlBuilder(string.IsNullOrWhiteSpace(image) ? DefaultImage : image).Build();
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
            await using var dataSource = NpgsqlDataSource.Create(ConnectionString);
            await using var command = dataSource.CreateCommand($"DROP SCHEMA IF EXISTS {TestSchema} CASCADE");
            await command.ExecuteNonQueryAsync();
        }
    }
}
