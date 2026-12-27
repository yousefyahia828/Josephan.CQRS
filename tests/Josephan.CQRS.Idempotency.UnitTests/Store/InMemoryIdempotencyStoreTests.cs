using Josephan.CQRS.Idempotency.InMemory;
using Josephan.CQRS.Idempotency.Testing;
using Xunit;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Store;

/// <summary>
/// Runs the shared store contract against the in-memory store, plus the tests that only apply to it.
/// </summary>
public class InMemoryIdempotencyStoreTests : IdempotencyStoreContractTests
{
    private InMemoryIdempotencyStore InMemoryStore => (InMemoryIdempotencyStore)Store;

    protected override IIdempotencyStore CreateStore(TimeProvider timeProvider)
        => new InMemoryIdempotencyStore(timeProvider);

    [Fact]
    public async Task TryClaim_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await Store.TryClaimAsync(NewKey(), Fingerprint, Lease, cts.Token));
    }

    [Fact]
    public async Task RemoveExpired_ReturnsTheExactNumberOfRemovedKeys()
    {
        await Claim(NewKey());
        await Claim(NewKey());

        PassLease();
        await Claim(NewKey());

        var removed = await InMemoryStore.RemoveExpiredAsync(CancellationToken.None);

        removed.ShouldBe(2);
    }
}
