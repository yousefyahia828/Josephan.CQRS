using Josephan.CQRS.UnitOfWork;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.SqlServer;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class SqlServerIdempotencyStore : ITransactionalIdempotencyStore, IExpiredKeyRemover, IIdempotencyStoreInitializer
{
    internal const int MaxCommandTypeLength = 400;

    private const int InProgress = 1;
    private const int Completed = 2;
    private const int MaxClaimAttempts = 5;
    private const int DuplicateKeyConstraint = 2627;
    private const int DuplicateKeyIndex = 2601;

    private readonly IDbTransactionAccessor _transactionAccessor;
    private readonly SqlServerStoreResources _resources;
    private readonly SqlServerIdempotencyOptions _options;
    private readonly TimeProvider _timeProvider;

    private readonly string _claimSql;
    private readonly string _selectSql;
    private readonly string _completeSql;
    private readonly string _releaseSql;
    private readonly string _removeExpiredSql;

    public SqlServerIdempotencyStore(
        IDbTransactionAccessor transactionAccessor,
        SqlServerStoreResources resources,
        SqlServerIdempotencyOptions options,
        TimeProvider timeProvider)
    {
        options.Validate();

        _transactionAccessor = transactionAccessor;
        _resources = resources;
        _options = options;
        _timeProvider = timeProvider;

        var table = $"{SqlServerIdentifier.Quote(options.Schema)}.{SqlServerIdentifier.Quote(options.TableName)}";
        const string Key = "CommandId = @command_id AND CommandType = @command_type";

        // Inserts the key, or takes over an expired one. No row is affected when a live key exists.
        // No HOLDLOCK: range locks would make unrelated commands wait for each other's transactions.
        _claimSql = $"""
            INSERT INTO {table} (CommandType, CommandId, Fingerprint, Status, ClaimToken, Response, ExpiresAt)
            SELECT @command_type, @command_id, @fingerprint, {InProgress}, @claim_token, NULL, @expires_at
            WHERE NOT EXISTS (SELECT 1 FROM {table} WHERE {Key});

            IF @@ROWCOUNT = 0
                UPDATE {table}
                SET Fingerprint = @fingerprint, Status = {InProgress}, ClaimToken = @claim_token,
                    Response = NULL, ExpiresAt = @expires_at
                WHERE {Key} AND ExpiresAt <= @now;
            """;

        _selectSql = $"SELECT Fingerprint, Status, Response FROM {table} WHERE {Key}";

        _completeSql = $"""
            UPDATE {table}
            SET Status = {Completed}, Response = @response, ExpiresAt = @expires_at
            WHERE {Key} AND ClaimToken = @claim_token AND Status = {InProgress}
            """;

        _releaseSql = $"DELETE FROM {table} WHERE {Key} AND ClaimToken = @claim_token AND Status = {InProgress}";

        _removeExpiredSql = $"""
            DELETE TOP (@batch_size) FROM {table} WITH (ROWLOCK, READPAST, READCOMMITTEDLOCK)
            WHERE ExpiresAt <= @now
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

            await using var connection = await OpenAsync(cancellationToken);

            var now = _timeProvider.GetUtcNow();
            var claimToken = Guid.NewGuid();

            await using (var claim = new SqlCommand(_claimSql, connection))
            {
                AddKey(claim, key);
                claim.Parameters.Add(Text("@fingerprint", fingerprint, 256));
                claim.Parameters.Add(Uuid("@claim_token", claimToken));
                claim.Parameters.Add(Timestamp("@expires_at", now.Add(lease)));
                claim.Parameters.Add(Timestamp("@now", now));

                try
                {
                    if (await claim.ExecuteNonQueryAsync(cancellationToken) > 0)
                    {
                        return new ClaimResult(ClaimStatus.Claimed, claimToken);
                    }
                }
                catch (SqlException exception) when (exception.Number is DuplicateKeyConstraint or DuplicateKeyIndex)
                {
                    // Another caller inserted the key first. Read what it stored.
                }
            }

            await using var select = new SqlCommand(_selectSql, connection);
            AddKey(select, key);

            await using var reader = await select.ExecuteReaderAsync(cancellationToken);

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

        SqlConnection? ownConnection = null;
        SqlCommand command;

        switch (_transactionAccessor.CurrentTransaction)
        {
            case null:
                ownConnection = await OpenAsync(cancellationToken);
                command = new SqlCommand(_completeSql, ownConnection);
                break;
            case SqlTransaction { Connection: { } connection } transaction:
                command = new SqlCommand(_completeSql, connection, transaction);
                break;
            default:
                throw new InvalidOperationException("The current transaction is not a valid SQL Server transaction.");
        }

        await using (ownConnection)
        await using (command)
        {
            AddKey(command, key);
            command.Parameters.Add(Uuid("@claim_token", claimToken));
            command.Parameters.Add(new SqlParameter("@response", SqlDbType.VarBinary, -1) { Value = response });
            command.Parameters.Add(Timestamp("@expires_at", _timeProvider.GetUtcNow().Add(retention)));

            return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
        }
    }

    public async ValueTask ReleaseAsync(IdempotencyKey key, Guid claimToken, CancellationToken cancellationToken)
    {
        ValidateKey(key);
        await EnsureReadyAsync(cancellationToken);

        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new SqlCommand(_releaseSql, connection);
        AddKey(command, key);
        command.Parameters.Add(Uuid("@claim_token", claimToken));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async ValueTask<int> RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        await EnsureReadyAsync(cancellationToken);

        await using var connection = await OpenAsync(cancellationToken);
        var total = 0;

        while (true)
        {
            await using var command = new SqlCommand(_removeExpiredSql, connection);
            command.Parameters.Add(Timestamp("@now", _timeProvider.GetUtcNow()));
            command.Parameters.Add(new SqlParameter("@batch_size", SqlDbType.Int) { Value = _options.CleanupBatchSize });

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

    private async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_resources.ConnectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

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
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        // One lock for every Josephan.CQRS package, so instances and packages that start at the same time
        // do not race while creating the shared schema.
        const string lockSql = """
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = N'josephan.cqrs.schema', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 60000;
            IF @result < 0 THROW 50000, 'Could not lock the schema for creation.', 1;
            """;

        await using (var lockCommand = new SqlCommand(lockSql, connection, transaction))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        var script = SqlServerIdempotencyScripts.GetCreateTableScript(_options.Schema, _options.TableName);

        await using (var createCommand = new SqlCommand(script, connection, transaction))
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

    private static void AddKey(SqlCommand command, IdempotencyKey key)
    {
        command.Parameters.Add(Text("@command_type", key.CommandType, MaxCommandTypeLength));
        command.Parameters.Add(Uuid("@command_id", key.CommandId));
    }

    private static SqlParameter Text(string name, string value, int size)
        => new(name, SqlDbType.NVarChar, size) { Value = value };

    private static SqlParameter Uuid(string name, Guid value)
        => new(name, SqlDbType.UniqueIdentifier) { Value = value };

    private static SqlParameter Timestamp(string name, DateTimeOffset value)
        => new(name, SqlDbType.DateTimeOffset) { Value = value.ToUniversalTime() };
}
