using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.UnitTests.Support;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.Security.Cryptography;
using Shouldly;

#pragma warning disable xUnit1051 // Calls on substitutes are setup/verification, not real cancellable operations

namespace Josephan.CQRS.Idempotency.UnitTests.Behaviors;

public class IdempotencyBehaviorInteractionTests
{
    private static readonly byte[] CommandBytes = [10, 20, 30];
    private static readonly byte[] ResponseBytes = [1, 2, 3];

    private readonly IIdempotencyStore _store = Substitute.For<IIdempotencyStore>();
    private readonly IIdempotencySerializer _serializer = Substitute.For<IIdempotencySerializer>();
    private readonly RequestHandlerDelegate<CreateOrderCommand, OrderResult> _next =
        Substitute.For<RequestHandlerDelegate<CreateOrderCommand, OrderResult>>();

    private readonly IdempotencyOptions _options = new()
    {
        Lease = TimeSpan.FromSeconds(30),
        Retention = TimeSpan.FromHours(1),
        CleanupInterval = TimeSpan.FromMinutes(5)
    };

    private readonly CreateOrderCommand _command = new(Guid.NewGuid(), "Book", 1);
    private readonly IdempotencyKey _key;
    private readonly IdempotencyBehavior<CreateOrderCommand, OrderResult> _behavior;

    public IdempotencyBehaviorInteractionTests()
    {
        _key = new IdempotencyKey(typeof(CreateOrderCommand).FullName!, _command.CommandId);
        _serializer.Serialize(Arg.Any<CreateOrderCommand>()).Returns(CommandBytes);
        _behavior = new IdempotencyBehavior<CreateOrderCommand, OrderResult>(_store, _serializer, _options);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private void StoreReturns(ClaimResult result)
        => _store
            .TryClaimAsync(
                Arg.Any<IdempotencyKey>(),
                Arg.Any<string>(),
                Arg.Any<TimeSpan>(),
                Arg.Any<CancellationToken>())
            .Returns(result);

    [Fact]
    public async Task Claimed_ExecutesHandler_ThenCompletesWithClaimToken()
    {
        var token = Guid.NewGuid();
        var expected = new OrderResult(Guid.NewGuid(), "Book");
        StoreReturns(new ClaimResult(ClaimStatus.Claimed, token));
        _serializer.Serialize(Arg.Any<OrderResult>()).Returns(ResponseBytes);
        _next(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>()).Returns(expected);

        var result = await _behavior.Handle(_command, _next, Ct);

        result.ShouldBe(expected);
        await _next.Received(1).Invoke(_command, Ct);
        await _store.Received(1).CompleteAsync(
            _key, token, ResponseBytes, _options.Retention, CancellationToken.None);
        await _store.DidNotReceiveWithAnyArgs().ReleaseAsync(default, default, default);
    }

    [Fact]
    public async Task Claim_UsesKeyLeaseAndCallerToken()
    {
        StoreReturns(new ClaimResult(ClaimStatus.Claimed, Guid.NewGuid()));
        _next(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(new OrderResult(Guid.NewGuid(), "Book"));

        await _behavior.Handle(_command, _next, Ct);

        await _store.Received(1).TryClaimAsync(
            _key, Arg.Any<string>(), _options.Lease, Ct);
    }

    [Fact]
    public async Task Claim_UsesSha256HexOfSerializedCommandAsFingerprint()
    {
        StoreReturns(new ClaimResult(ClaimStatus.Claimed, Guid.NewGuid()));
        _next(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(new OrderResult(Guid.NewGuid(), "Book"));
        var expectedFingerprint = Convert.ToHexString(SHA256.HashData(CommandBytes));

        await _behavior.Handle(_command, _next, Ct);

        await _store.Received(1).TryClaimAsync(
            _key, expectedFingerprint, _options.Lease, Ct);
    }

    [Fact]
    public async Task Claimed_WhenHandlerThrows_ReleasesWithToken_AndDoesNotComplete()
    {
        var token = Guid.NewGuid();
        var failure = new InvalidOperationException("boom");
        StoreReturns(new ClaimResult(ClaimStatus.Claimed, token));
        _next(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => _behavior.Handle(_command, _next, Ct));

        thrown.ShouldBeSameAs(failure);
        await _store.Received(1).ReleaseAsync(_key, token, CancellationToken.None);
        await _store.DidNotReceiveWithAnyArgs().CompleteAsync(default, default, default!, default, default);
    }

    [Fact]
    public async Task Claimed_WhenCallerCancelled_StillReleasesWithNoneToken()
    {
        var token = Guid.NewGuid();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        StoreReturns(new ClaimResult(ClaimStatus.Claimed, token));
        _next(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        await Should.ThrowAsync<OperationCanceledException>(() => _behavior.Handle(_command, _next, cts.Token));

        await _store.Received(1).ReleaseAsync(_key, token, CancellationToken.None);
    }

    [Fact]
    public async Task Completed_ReturnsDeserializedResponse_WithoutRunningHandler()
    {
        var cached = new OrderResult(Guid.NewGuid(), "Book");
        StoreReturns(new ClaimResult(ClaimStatus.Completed, Response: ResponseBytes));
        _serializer.Deserialize<OrderResult>(ResponseBytes).Returns(cached);

        var result = await _behavior.Handle(_command, _next, Ct);

        result.ShouldBe(cached);
        _next.ReceivedCalls().ShouldBeEmpty();
        await _store.DidNotReceiveWithAnyArgs().CompleteAsync(default, default, default!, default, default);
        await _store.DidNotReceiveWithAnyArgs().ReleaseAsync(default, default, default);
    }

    [Fact]
    public async Task InProgress_ThrowsInProgressException_WithoutRunningHandler()
    {
        StoreReturns(new ClaimResult(ClaimStatus.InProgress));

        var exception = await Should.ThrowAsync<IdempotencyInProgressException>(() => _behavior.Handle(_command, _next, Ct));

        exception.Key.ShouldBe(_key);
        _next.ReceivedCalls().ShouldBeEmpty();
        await _store.DidNotReceiveWithAnyArgs().CompleteAsync(default, default, default!, default, default);
        await _store.DidNotReceiveWithAnyArgs().ReleaseAsync(default, default, default);
    }

    [Fact]
    public async Task Mismatch_ThrowsMismatchException_WithoutRunningHandler()
    {
        StoreReturns(new ClaimResult(ClaimStatus.Mismatch));

        var exception = await Should.ThrowAsync<IdempotencyKeyMismatchException>(() => _behavior.Handle(_command, _next, Ct));

        exception.Key.ShouldBe(_key);
        _next.ReceivedCalls().ShouldBeEmpty();
        await _store.DidNotReceiveWithAnyArgs().CompleteAsync(default, default, default!, default, default);
        await _store.DidNotReceiveWithAnyArgs().ReleaseAsync(default, default, default);
    }

    [Fact]
    public async Task EmptyCommandId_Throws_BeforeTouchingStoreOrHandler()
    {
        var command = new CreateOrderCommand(Guid.Empty, "Book", 1);

        await Should.ThrowAsync<ArgumentException>(() => _behavior.Handle(command, _next, Ct));

        _store.ReceivedCalls().ShouldBeEmpty();
        _next.ReceivedCalls().ShouldBeEmpty();
    }
}
