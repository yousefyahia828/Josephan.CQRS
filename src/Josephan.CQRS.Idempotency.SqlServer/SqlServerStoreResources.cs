using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.SqlServer;

/// <summary>
/// What the stores of all scopes share: the connection string and whether the schema is ready.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class SqlServerStoreResources(string connectionString) : IDisposable
{
    private volatile bool _ready;

    public string ConnectionString { get; } = connectionString;

    public SemaphoreSlim InitLock { get; } = new(1, 1);

    public bool Ready
    {
        get => _ready;
        set => _ready = value;
    }

    public void Dispose() => InitLock.Dispose();
}
