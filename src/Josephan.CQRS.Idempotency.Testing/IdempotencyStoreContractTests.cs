using Microsoft.Extensions.Time.Testing;
using Xunit;
using Shouldly;

namespace Josephan.CQRS.Idempotency.Testing;

/// <summary>
/// The behavioral contract every <see cref="IIdempotencyStore"/> implementation must satisfy.
/// </summary>
/// <remarks>
/// Inherit from this class in the test project of a store implementation and implement
/// <see cref="CreateStore"/>. Every test then runs against that store.
/// <para>
/// Time is controlled through <see cref="Time"/>, so a store must read the current time from the
/// <see cref="TimeProvider"/> it is given (and send it to the database as a parameter) instead of
/// using the database clock. Every test uses unique keys, so tests can share the same storage.
/// </para>
/// </remarks>
public abstract class IdempotencyStoreContractTests
{
    protected static readonly TimeSpan Lease = TimeSpan.FromSeconds(30);
    protected static readonly TimeSpan Retention = TimeSpan.FromHours(1);
    protected const string Fingerprint = "fingerprint-a";
    private readonly Lazy<IIdempotencyStore> _store;

    protected IdempotencyStoreContractTests()
    {
        _store = new Lazy<IIdempotencyStore>(() => CreateStore(Time));
    }

    /// <summary>
    /// The clock the store under test must use.
    /// </summary>
    protected FakeTimeProvider Time { get; } = new();

    /// <summary>
    /// The store under test, created once per test.
    /// </summary>
    protected IIdempotencyStore Store => _store.Value;

    /// <summary>
    /// Creates the store under test. It must take the current time from <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="timeProvider">The fake clock owned by the test.</param>
    protected abstract IIdempotencyStore CreateStore(TimeProvider timeProvider);

    protected static IdempotencyKey NewKey(string type = "Orders.CreateOrder")
        => new(type, Guid.NewGuid());

    protected ValueTask<ClaimResult> Claim(IdempotencyKey key, string fingerprint = Fingerprint)
        => Store.TryClaimAsync(key, fingerprint, Lease, CancellationToken.None);

    protected ValueTask<bool> Complete(IdempotencyKey key, Guid token, byte[] response)
        => Store.CompleteAsync(key, token, response, Retention, CancellationToken.None);

    protected ValueTask Release(IdempotencyKey key, Guid token)
        => Store.ReleaseAsync(key, token, CancellationToken.None);

    protected void PassLease() => Time.Advance(Lease + TimeSpan.FromSeconds(1));

    protected void PassRetention() => Time.Advance(Retention + TimeSpan.FromSeconds(1));

    [Fact]
    public async Task TryClaim_FirstCall_ReturnsClaimedWithToken()
    {
        var result = await Claim(NewKey());

        result.Status.ShouldBe(ClaimStatus.Claimed);
        result.ClaimToken.ShouldNotBe(Guid.Empty);
        result.Response.ShouldBeNull();
    }

    [Fact]
    public async Task TryClaim_WhileInProgress_ReturnsInProgressWithoutToken()
    {
        var key = NewKey();
        await Claim(key);

        var second = await Claim(key);

        second.Status.ShouldBe(ClaimStatus.InProgress);
        second.ClaimToken.ShouldBe(Guid.Empty);
        second.Response.ShouldBeNull();
    }

    [Fact]
    public async Task TryClaim_AfterComplete_ReturnsCompletedWithResponse()
    {
        var key = NewKey();
        var claim = await Claim(key);
        var response = new byte[] { 1, 2, 3 };
        await Complete(key, claim.ClaimToken, response);

        var result = await Claim(key);

        result.Status.ShouldBe(ClaimStatus.Completed);
        result.Response.ShouldBe(response);
        result.ClaimToken.ShouldBe(Guid.Empty);
    }

    [Fact]
    public async Task TryClaim_DifferentFingerprintWhileInProgress_ReturnsMismatch()
    {
        var key = NewKey();
        await Claim(key);

        var result = await Claim(key, "fingerprint-b");

        result.Status.ShouldBe(ClaimStatus.Mismatch);
        result.Response.ShouldBeNull();
    }

    [Fact]
    public async Task TryClaim_DifferentFingerprintAfterComplete_ReturnsMismatch()
    {
        var key = NewKey();
        var claim = await Claim(key);
        await Complete(key, claim.ClaimToken, [1]);

        var result = await Claim(key, "fingerprint-b");

        result.Status.ShouldBe(ClaimStatus.Mismatch);
        result.Response.ShouldBeNull();
    }

    [Fact]
    public async Task TryClaim_AfterLeaseExpires_ReturnsClaimedWithNewToken()
    {
        var key = NewKey();
        var first = await Claim(key);

        PassLease();
        var second = await Claim(key);

        second.Status.ShouldBe(ClaimStatus.Claimed);
        second.ClaimToken.ShouldNotBe(Guid.Empty);
        second.ClaimToken.ShouldNotBe(first.ClaimToken);
    }

    [Fact]
    public async Task TryClaim_BeforeLeaseExpires_ReturnsInProgress()
    {
        var key = NewKey();
        await Claim(key);

        Time.Advance(Lease - TimeSpan.FromSeconds(1));
        var second = await Claim(key);

        second.Status.ShouldBe(ClaimStatus.InProgress);
    }

    [Fact]
    public async Task TryClaim_AfterRetentionExpires_ReturnsClaimedAgain()
    {
        var key = NewKey();
        var claim = await Claim(key);
        await Complete(key, claim.ClaimToken, [1]);

        PassRetention();
        var result = await Claim(key);

        result.Status.ShouldBe(ClaimStatus.Claimed);
        result.Response.ShouldBeNull();
    }

    [Fact]
    public async Task TryClaim_BeforeRetentionExpires_ReturnsCompleted()
    {
        var key = NewKey();
        var claim = await Claim(key);
        await Complete(key, claim.ClaimToken, [1]);

        Time.Advance(Retention - TimeSpan.FromSeconds(1));
        var result = await Claim(key);

        result.Status.ShouldBe(ClaimStatus.Completed);
    }

    [Fact]
    public async Task TryClaim_DifferentKeys_AreIndependent()
    {
        var first = await Claim(NewKey());
        var second = await Claim(NewKey());

        first.Status.ShouldBe(ClaimStatus.Claimed);
        second.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task TryClaim_SameIdDifferentCommandType_AreIndependent()
    {
        var id = Guid.NewGuid();

        var create = await Claim(new IdempotencyKey("Orders.CreateOrder", id));
        var cancel = await Claim(new IdempotencyKey("Orders.CancelOrder", id));

        create.Status.ShouldBe(ClaimStatus.Claimed);
        cancel.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task Complete_WithStaleToken_IsIgnored()
    {
        var key = NewKey();
        var stale = await Claim(key);

        PassLease();
        var current = await Claim(key);

        await Complete(key, stale.ClaimToken, [9, 9, 9]);

        var afterStale = await Claim(key);
        afterStale.Status.ShouldBe(ClaimStatus.InProgress);

        await Complete(key, current.ClaimToken, [1, 2, 3]);

        var afterCurrent = await Claim(key);
        afterCurrent.Status.ShouldBe(ClaimStatus.Completed);
        afterCurrent.Response.ShouldBe(new byte[] { 1, 2, 3 });
    }

    [Fact]
    public async Task Complete_WithUnknownToken_IsIgnored()
    {
        var key = NewKey();
        await Claim(key);

        await Complete(key, Guid.NewGuid(), [1]);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.InProgress);
    }

    [Fact]
    public async Task Complete_ForUnknownKey_DoesNothing()
    {
        var key = NewKey();

        await Complete(key, Guid.NewGuid(), [1]);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task Complete_Twice_KeepsFirstResponse()
    {
        var key = NewKey();
        var claim = await Claim(key);

        await Complete(key, claim.ClaimToken, [1]);
        await Complete(key, claim.ClaimToken, [2]);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Completed);
        result.Response.ShouldBe(new byte[] { 1 });
    }

    [Fact]
    public async Task Release_WithCorrectToken_AllowsNewClaim()
    {
        var key = NewKey();
        var claim = await Claim(key);

        await Release(key, claim.ClaimToken);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Claimed);
        result.ClaimToken.ShouldNotBe(claim.ClaimToken);
    }

    [Fact]
    public async Task Release_WithWrongToken_IsIgnored()
    {
        var key = NewKey();
        await Claim(key);

        await Release(key, Guid.NewGuid());

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.InProgress);
    }

    [Fact]
    public async Task Release_WithStaleToken_DoesNotRemoveNewerClaim()
    {
        var key = NewKey();
        var stale = await Claim(key);

        PassLease();
        await Claim(key);

        await Release(key, stale.ClaimToken);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.InProgress);
    }

    [Fact]
    public async Task Release_AfterComplete_IsIgnored()
    {
        var key = NewKey();
        var claim = await Claim(key);
        await Complete(key, claim.ClaimToken, [1]);

        await Release(key, claim.ClaimToken);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Completed);
    }

    [Fact]
    public async Task Release_ForUnknownKey_DoesNothing()
    {
        await Release(NewKey(), Guid.NewGuid());
    }

    [Fact]
    public async Task ConcurrentClaims_OnlyOneWins()
    {
        var key = NewKey();

        var statuses = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ =>
                Task.Run(async () => (await Claim(key)).Status)));

        statuses.Count(s => s == ClaimStatus.Claimed).ShouldBe(1);
        statuses.Count(s => s == ClaimStatus.InProgress).ShouldBe(99);
    }

    [Fact]
    public async Task ConcurrentClaims_AfterLeaseExpires_OnlyOneTakesOver()
    {
        var key = NewKey();
        await Claim(key);
        PassLease();

        var statuses = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ =>
                Task.Run(async () => (await Claim(key)).Status)));

        statuses.Count(s => s == ClaimStatus.Claimed).ShouldBe(1);
        statuses.Count(s => s == ClaimStatus.InProgress).ShouldBe(99);
    }

    [Fact]
    public async Task Complete_ReturnsTrueOnlyWhileTheClaimIsHeld()
    {
        var key = NewKey();
        var stale = await Claim(key);

        PassLease();
        var current = await Claim(key);

        (await Complete(key, stale.ClaimToken, [1])).ShouldBeFalse();
        (await Complete(key, current.ClaimToken, [2])).ShouldBeTrue();
        (await Complete(key, current.ClaimToken, [3])).ShouldBeFalse();
    }

    private IExpiredKeyRemover GetRemoverOrSkip()
    {
        Assert.SkipUnless(
            Store is IExpiredKeyRemover,
            "The store under test does not implement IExpiredKeyRemover.");

        return (IExpiredKeyRemover)Store;
    }

    [Fact]
    public async Task RemoveExpired_KeepsLiveEntries()
    {
        var remover = GetRemoverOrSkip();
        var key = NewKey();
        await Claim(key);

        await remover.RemoveExpiredAsync(CancellationToken.None);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.InProgress);
    }

    [Fact]
    public async Task RemoveExpired_RemovesExpiredEntries()
    {
        var remover = GetRemoverOrSkip();
        var key = NewKey();
        await Claim(key);

        PassLease();
        var removed = await remover.RemoveExpiredAsync(CancellationToken.None);

        (removed >= 1).ShouldBeTrue();
        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Claimed);
    }

    [Fact]
    public async Task RemoveExpired_KeepsCompletedEntriesWithinRetention()
    {
        var remover = GetRemoverOrSkip();
        var key = NewKey();
        var claim = await Claim(key);
        await Complete(key, claim.ClaimToken, [1]);

        PassLease();
        await remover.RemoveExpiredAsync(CancellationToken.None);

        var result = await Claim(key);
        result.Status.ShouldBe(ClaimStatus.Completed);
    }
}
