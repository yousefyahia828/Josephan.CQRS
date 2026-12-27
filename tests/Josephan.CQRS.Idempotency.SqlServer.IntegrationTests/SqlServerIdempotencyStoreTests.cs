using System.Data.Common;
using Josephan.CQRS.Idempotency.Testing;
using Josephan.CQRS.UnitOfWork;
using NSubstitute;
using Shouldly;

namespace Josephan.CQRS.Idempotency.SqlServer.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class SqlServerIdempotencyStoreTests(SqlServerFixture fixture)
    : IdempotencyStoreContractTests
{
    protected override IIdempotencyStore CreateStore(TimeProvider timeProvider)
    {
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        transactionAccessor.CurrentTransaction.Returns((DbTransaction?)null);

        return new SqlServerIdempotencyStore(
            transactionAccessor,
            new SqlServerStoreResources(fixture.ConnectionString),
            new SqlServerIdempotencyOptions { Schema = SqlServerFixture.TestSchema, CleanupBatchSize = 2 },
            timeProvider);
    }

    [Fact]
    public async Task TryClaim_CancelledToken_Throws()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(
            async () => await Store.TryClaimAsync(NewKey(), Fingerprint, Lease, source.Token));
    }

    [Fact]
    public async Task TryClaim_TooLongCommandType_Throws()
    {
        var key = new IdempotencyKey(
            new string('x', SqlServerIdempotencyStore.MaxCommandTypeLength + 1), Guid.NewGuid());

        await Should.ThrowAsync<ArgumentException>(
            async () => await Store.TryClaimAsync(key, Fingerprint, Lease, CancellationToken.None));
    }

    [Fact]
    public async Task CommandTypes_ThatDifferOnlyInCase_AreDifferentKeys()
    {
        var id = Guid.NewGuid();

        var upper = await Claim(new IdempotencyKey("Test.Command", id));
        var lower = await Claim(new IdempotencyKey("test.command", id));

        upper.Status.ShouldBe(ClaimStatus.Claimed);
        lower.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task RemoveExpired_DeletesEveryExpiredKey_EvenWhenItNeedsSeveralBatches()
    {
        var keys = Enumerable.Range(0, 5).Select(_ => NewKey()).ToList();

        foreach (var key in keys)
        {
            await Claim(key);
        }

        PassLease();

        var removed = await ((IExpiredKeyRemover)Store).RemoveExpiredAsync(CancellationToken.None);

        (removed >= 5).ShouldBeTrue();
        var ids = string.Join(",", keys.Select(k => $"'{k.CommandId}'"));
        var remaining = await fixture.ScalarAsync(
            $"SELECT COUNT(*) FROM [{SqlServerFixture.TestSchema}].[IdempotencyKeys] WHERE CommandId IN ({ids})");
        ((int)remaining!).ShouldBe(0);
    }

    [Fact]
    public async Task ManyStores_CreatingTheSameSchema_AllSucceed()
    {
        var schema = "idem_" + Guid.NewGuid().ToString("N")[..16];
        var accessor = Substitute.For<IDbTransactionAccessor>();

        try
        {
            var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
            {
                var store = new SqlServerIdempotencyStore(
                    accessor,
                    new SqlServerStoreResources(fixture.ConnectionString),
                    new SqlServerIdempotencyOptions { Schema = schema },
                    TimeProvider.System);

                return (await store.TryClaimAsync(NewKey(), Fingerprint, Lease, CancellationToken.None)).Status;
            })));

            statuses.ShouldAllBe(status => status == ClaimStatus.Claimed);
        }
        finally
        {
            await fixture.DropSchemaAsync(schema);
        }
    }
}
