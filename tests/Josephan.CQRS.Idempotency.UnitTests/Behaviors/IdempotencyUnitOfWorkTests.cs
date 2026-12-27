using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.InMemory;
using Josephan.CQRS.Idempotency.Serialization;
using Josephan.CQRS.Idempotency.UnitTests.Support;
using Josephan.CQRS.UnitOfWork;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

#pragma warning disable xUnit1051 // Calls on substitutes are setup/verification, not real cancellable operations

namespace Josephan.CQRS.Idempotency.UnitTests.Behaviors;

public class IdempotencyUnitOfWorkTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _transaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly CreateOrderCommand _command = new(Guid.NewGuid(), "Book", 1);
    private int _executions;

    public IdempotencyUnitOfWorkTests()
    {
        _transaction.IsOwner.Returns(true);
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_transaction);
    }

    private Task<OrderResult> Run(IIdempotencyStore store)
    {
        var idempotency = new IdempotencyBehavior<CreateOrderCommand, OrderResult>(
            store, new JsonIdempotencySerializer(), new IdempotencyOptions());

        return new UnitOfWorkBehavior<CreateOrderCommand, OrderResult>(_unitOfWork).Handle(
            _command,
            (request, ct) => idempotency.Handle(
                request,
                (_, _) =>
                {
                    _executions++;
                    return Task.FromResult(new OrderResult(Guid.NewGuid(), "Book"));
                },
                ct),
            CancellationToken.None);
    }

    private static ITransactionalIdempotencyStore TransactionalStore(bool completed)
    {
        var store = Substitute.For<ITransactionalIdempotencyStore>();
        store.TryClaimAsync(default, default!, default, default)
            .ReturnsForAnyArgs(new ClaimResult(ClaimStatus.Claimed, Guid.NewGuid()));
        store.CompleteAsync(default, default, default!, default, default)
            .ReturnsForAnyArgs(completed);
        return store;
    }

    [Fact]
    public async Task InMemory_AfterCommit_ReplaysTheResponse()
    {
        var store = new InMemoryIdempotencyStore(TimeProvider.System);

        var first = await Run(store);
        var second = await Run(store);

        second.ShouldBe(first);
        _executions.ShouldBe(1);
    }

    [Fact]
    public async Task InMemory_CommitFailure_ReleasesTheKey()
    {
        var store = new InMemoryIdempotencyStore(TimeProvider.System);
        _transaction.CommitAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("commit"));

        await Should.ThrowAsync<InvalidOperationException>(() => Run(store));
        await Should.ThrowAsync<InvalidOperationException>(() => Run(store));

        _executions.ShouldBe(2);
    }

    [Fact]
    public async Task Transactional_CommitFailure_ReleasesTheKey()
    {
        var store = TransactionalStore(completed: true);
        _transaction.CommitAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("commit"));

        await Should.ThrowAsync<InvalidOperationException>(() => Run(store));

        await store.ReceivedWithAnyArgs(1).ReleaseAsync(default, default, default);
    }

    [Fact]
    public async Task Transactional_LostClaim_RollsBack()
    {
        var store = TransactionalStore(completed: false);

        await Should.ThrowAsync<IdempotencyClaimLostException>(() => Run(store));

        await _transaction.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}
