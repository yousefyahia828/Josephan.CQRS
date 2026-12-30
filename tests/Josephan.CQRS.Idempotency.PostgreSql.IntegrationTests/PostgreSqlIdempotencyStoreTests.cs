using Josephan.CQRS.Idempotency.Testing;
using Josephan.CQRS.UnitOfWork;
using Npgsql;
using NSubstitute;
using Shouldly;
using System.Data.Common;

namespace Josephan.CQRS.Idempotency.PostgreSql.IntegrationTests;

/// <summary>
/// Runs the shared store contract against PostgreSQL, plus the tests that only apply to this store.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class PostgreSqlIdempotencyStoreTests(PostgreSqlFixture fixture)
    : IdempotencyStoreContractTests, IAsyncDisposable
{
    private PostgreSqlIdempotencyStore? _store;
    private NpgsqlDataSource? _dataSource;

    protected override IIdempotencyStore CreateStore(TimeProvider timeProvider)
    {
        _dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);

        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();

        transactionAccessor.CurrentTransaction.Returns((DbTransaction?)null);

        _store = new PostgreSqlIdempotencyStore(
            transactionAccessor,
            _dataSource,
            new PostgreSqlIdempotencyOptions
            {
                Schema = PostgreSqlFixture.TestSchema,
                CleanupBatchSize = 2
            },
            timeProvider,
            ownsDataSource: true);

        return _store;
    }

    public async ValueTask DisposeAsync()
    {
        if (_store is not null)
        {
            await _store.DisposeAsync();
        }
    }

    [Fact]
    public async Task TryClaim_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await Store.TryClaimAsync(NewKey(), Fingerprint, Lease, cts.Token));
    }

    [Fact]
    public async Task TryClaim_TooLongCommandType_Throws()
    {
        var key = new IdempotencyKey(
            new string('x', PostgreSqlIdempotencyStore.MaxCommandTypeLength + 1),
            Guid.NewGuid());

        await Should.ThrowAsync<ArgumentException>(async () => await Store.TryClaimAsync(key, Fingerprint, Lease, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveExpired_DeletesEveryExpiredKey_EvenWhenItNeedsSeveralBatches()
    {
        var remover = (IExpiredKeyRemover)Store;
        var keys = Enumerable.Range(0, 5).Select(_ => NewKey()).ToList();

        foreach (var key in keys)
        {
            await Claim(key);
        }

        PassLease();
        var removed = await remover.RemoveExpiredAsync(CancellationToken.None);

        (removed >= 5).ShouldBeTrue();

        await using var command = _dataSource!.CreateCommand(
            $"SELECT count(*) FROM \"{PostgreSqlFixture.TestSchema}\".\"idempotency_keys\" WHERE command_id = ANY(@ids)");
        command.Parameters.AddWithValue("ids", keys.Select(k => k.CommandId).ToArray());

        var remaining = (long)(await command.ExecuteScalarAsync(CancellationToken.None))!;

        remaining.ShouldBe(0);
    }
}
