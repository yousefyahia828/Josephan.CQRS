using System.Diagnostics;
using Npgsql;

namespace Josephan.CQRS.Idempotency.PostgreSql;

/// <summary>
/// What the stores of all scopes share: the data source and whether the schema is ready.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class PostgreSqlStoreResources(NpgsqlDataSource dataSource, bool ownsDataSource)
    : IAsyncDisposable, IDisposable
{
    private volatile bool _ready;

    public NpgsqlDataSource DataSource { get; } = dataSource;

    public SemaphoreSlim InitLock { get; } = new(1, 1);

    public bool Ready
    {
        get => _ready;
        set => _ready = value;
    }

    public void Dispose()
    {
        InitLock.Dispose();

        if (ownsDataSource)
        {
            DataSource.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        InitLock.Dispose();

        if (ownsDataSource)
        {
            await DataSource.DisposeAsync();
        }
    }
}
