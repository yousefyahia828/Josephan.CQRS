using Josephan.CQRS.UnitOfWork;
using Npgsql;
using NpgsqlTypes;
using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.PostgreSql;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class PostgreSqlIdempotencyStore : ITransactionalIdempotencyStore, IExpiredKeyRemover, IIdempotencyStoreInitializer, IAsyncDisposable, IDisposable
{
    internal const int MaxCommandTypeLength = 512;

    private const int InProgress = 1;
    private const int Completed = 2;
    private const int MaxClaimAttempts = 5;

    private readonly IDbTransactionAccessor _transactionAccessor;
    private readonly PostgreSqlStoreResources _resources;
    private readonly NpgsqlDataSource _dataSource;
    private readonly PostgreSqlIdempotencyOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly bool _ownsResources;

    private readonly string _claimSql;
    private readonly string _selectSql;
    private readonly string _completeSql;
    private readonly string _releaseSql;
    private readonly string _removeExpiredSql;

    public PostgreSqlIdempotencyStore(
        IDbTransactionAccessor transactionAccessor,
        NpgsqlDataSource dataSource,
        PostgreSqlIdempotencyOptions options,
        TimeProvider timeProvider,
        bool ownsDataSource)
        : this(transactionAccessor, new PostgreSqlStoreResources(dataSource, ownsDataSource), options, timeProvider)
    {
        _ownsResources = true;
    }

    public PostgreSqlIdempotencyStore(
        IDbTransactionAccessor transactionAccessor,
        PostgreSqlStoreResources resources,
        PostgreSqlIdempotencyOptions options,
        TimeProvider timeProvider)
    {
        options.Validate();

        _transactionAccessor = transactionAccessor;
        _resources = resources;
        _dataSource = resources.DataSource;
        _options = options;
        _timeProvider = timeProvider;

        var table = $"{PostgreSqlIdentifier.Quote(options.Schema)}.{PostgreSqlIdentifier.Quote(options.TableName)}";

        // Inserts the key, or takes over an expired one. No row comes back when a live key exists.
        _claimSql = $"""
            INSERT INTO {table} (command_type, command_id, fingerprint, status, claim_token, response, expires_at)
            VALUES (@command_type, @command_id, @fingerprint, {InProgress}, @claim_token, NULL, @expires_at)
            ON CONFLICT (command_id, command_type) DO UPDATE
            SET fingerprint = EXCLUDED.fingerprint,
                status = {InProgress},
                claim_token = EXCLUDED.claim_token,
                response = NULL,
                expires_at = EXCLUDED.expires_at
            WHERE {table}.expires_at <= @now
            RETURNING claim_token
            """;

        _selectSql = $"""
            SELECT fingerprint, status, response
            FROM {table}
            WHERE command_id = @command_id AND command_type = @command_type
            """;

        _completeSql = $"""
            UPDATE {table}
            SET status = {Completed}, response = @response, expires_at = @expires_at
            WHERE command_id = @command_id
              AND command_type = @command_type
              AND claim_token = @claim_token
              AND status = {InProgress}
            """;

        _releaseSql = $"""
            DELETE FROM {table}
            WHERE command_id = @command_id
              AND command_type = @command_type
              AND claim_token = @claim_token
              AND status = {InProgress}
            """;

        _removeExpiredSql = $"""
            DELETE FROM {table}
            WHERE (command_id, command_type) IN (
                SELECT command_id, command_type
                FROM {table}
                WHERE expires_at <= @now
                ORDER BY expires_at
                LIMIT @batch_size
                FOR UPDATE SKIP LOCKED)
            """;
    }

    public async ValueTask<ClaimResult> TryClaimAsync(
        IdempotencyKey key,
        string fingerprint,
        TimeSpan lease,
        CancellationToken cancellationToken)
    {
        ValidateKey(key);
        await EnsureReadyAsync(cancellationToken);

        for (var attempt = 0; attempt < MaxClaimAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = _timeProvider.GetUtcNow();
            var claimToken = Guid.NewGuid();

            await using (var claim = _dataSource.CreateCommand(_claimSql))
            {
                AddKey(claim, key);
                claim.Parameters.Add(Text("fingerprint", fingerprint));
                claim.Parameters.Add(Uuid("claim_token", claimToken));
                claim.Parameters.Add(Timestamp("expires_at", now.Add(lease)));
                claim.Parameters.Add(Timestamp("now", now));

                if (await claim.ExecuteScalarAsync(cancellationToken) is not null)
                {
                    return new ClaimResult(ClaimStatus.Claimed, claimToken);
                }
            }

            await using var selectCommand = _dataSource.CreateCommand(_selectSql);
            AddKey(selectCommand, key);
            await using var reader = await selectCommand.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                // The key was removed between the two statements: try to claim it again.
                continue;
            }

            var storedFingerprint = reader.GetString(0);
            var status = reader.GetInt16(1);
            var response = reader.IsDBNull(2) ? null : reader.GetFieldValue<byte[]>(2);

            if (!string.Equals(fingerprint, storedFingerprint, StringComparison.Ordinal))
            {
                return new ClaimResult(ClaimStatus.Mismatch);
            }

            return status == Completed
                ? new ClaimResult(ClaimStatus.Completed, Response: response)
                : new ClaimResult(ClaimStatus.InProgress);
        }

        throw new InvalidOperationException(
            $"Could not claim the idempotency key after {MaxClaimAttempts} attempts because it kept changing.");
    }

    public async ValueTask<bool> CompleteAsync(
        IdempotencyKey key,
        Guid claimToken,
        byte[] response,
        TimeSpan retention,
        CancellationToken cancellationToken)
    {
        ValidateKey(key);
        await EnsureReadyAsync(cancellationToken);

        var transaction = _transactionAccessor.CurrentTransaction;

        await using var command = transaction switch
        {
            null => _dataSource.CreateCommand(_completeSql),

            NpgsqlTransaction { Connection: { } connection } npgsqlTransaction
                => new NpgsqlCommand(_completeSql, connection, npgsqlTransaction),

            _ => throw new InvalidOperationException(
                "The current transaction is not a valid PostgreSQL transaction.")
        };

        AddKey(command, key);
        command.Parameters.Add(Uuid("claim_token", claimToken));
        command.Parameters.Add(new NpgsqlParameter("response", NpgsqlDbType.Bytea)
        {
            Value = response
        });
        command.Parameters.Add(Timestamp(
            "expires_at",
            _timeProvider.GetUtcNow().Add(retention)));

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async ValueTask ReleaseAsync(
        IdempotencyKey key,
        Guid claimToken,
        CancellationToken cancellationToken)
    {
        ValidateKey(key);
        await EnsureReadyAsync(cancellationToken);

        await using var command = _dataSource.CreateCommand(_releaseSql);
        AddKey(command, key);
        command.Parameters.Add(Uuid("claim_token", claimToken));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async ValueTask<int> RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        await EnsureReadyAsync(cancellationToken);

        var total = 0;

        while (true)
        {
            await using var command = _dataSource.CreateCommand(_removeExpiredSql);
            command.Parameters.Add(Timestamp("now", _timeProvider.GetUtcNow()));
            command.Parameters.Add(new NpgsqlParameter("batch_size", NpgsqlDbType.Integer)
            {
                Value = _options.CleanupBatchSize
            });

            var removed = await command.ExecuteNonQueryAsync(cancellationToken);
            total += removed;

            if (removed < _options.CleanupBatchSize)
            {
                return total;
            }
        }
    }

    public ValueTask InitializeAsync(CancellationToken cancellationToken)
        => EnsureReadyAsync(cancellationToken);

    // A store that shares its resources leaves them to the container.
    public void Dispose()
    {
        if (_ownsResources)
        {
            _resources.Dispose();
        }
    }

    public ValueTask DisposeAsync()
        => _ownsResources ? _resources.DisposeAsync() : ValueTask.CompletedTask;

    private async ValueTask EnsureReadyAsync(CancellationToken cancellationToken)
    {
        if (_resources.Ready)
        {
            return;
        }

        await _resources.InitLock.WaitAsync(cancellationToken);

        try
        {
            if (_resources.Ready)
            {
                return;
            }

            if (_options.SchemaProvisioning == SchemaProvisioning.Auto)
            {
                await CreateSchemaAsync(cancellationToken);
            }

            _resources.Ready = true;
        }
        finally
        {
            _resources.InitLock.Release();
        }
    }

    private async Task CreateSchemaAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // One lock for every Josephan.CQRS package, so instances and packages that start at the same time
        // do not race while creating the shared schema.
        await using (var lockCommand = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('josephan.cqrs.schema'))", connection, transaction))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        var script = PostgreSqlIdempotencyScripts.GetCreateTableScript(_options.Schema, _options.TableName);

        await using (var createCommand = new NpgsqlCommand(script, connection, transaction))
        {
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static void ValidateKey(IdempotencyKey key)
    {
        if (key.CommandType.Length > MaxCommandTypeLength)
        {
            throw new ArgumentException(
                $"The command type name is longer than {MaxCommandTypeLength} characters: '{key.CommandType}'.",
                nameof(key));
        }
    }

    private static void AddKey(NpgsqlCommand command, IdempotencyKey key)
    {
        command.Parameters.Add(Text("command_type", key.CommandType));
        command.Parameters.Add(Uuid("command_id", key.CommandId));
    }

    private static NpgsqlParameter Text(string name, string value)
        => new(name, NpgsqlDbType.Text) { Value = value };

    private static NpgsqlParameter Uuid(string name, Guid value)
        => new(name, NpgsqlDbType.Uuid) { Value = value };

    private static NpgsqlParameter Timestamp(string name, DateTimeOffset value)
        => new(name, NpgsqlDbType.TimestampTz) { Value = value.UtcDateTime };
}
