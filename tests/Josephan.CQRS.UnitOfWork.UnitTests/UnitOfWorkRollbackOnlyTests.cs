using Shouldly;

namespace Josephan.CQRS.UnitOfWork.UnitTests;

public sealed class UnitOfWorkRollbackOnlyTests
{
    [Fact]
    public async Task Handle_WhenNestedFailureIsSwallowed_RollsBackAndThrows()
    {
        var unitOfWork = new FakeUnitOfWork();
        var outer = new UnitOfWorkBehavior<RollbackCommand, string>(unitOfWork);
        var inner = new UnitOfWorkBehavior<RollbackCommand, string>(unitOfWork);
        var failure = new ApplicationException("Inner failed");
        bool? outcome = null;

        var act = () => outer.Handle(
            new RollbackCommand(),
            async (_, token) =>
            {
                UnitOfWorkHooks.OnEnded(committed =>
                {
                    outcome = committed;
                    return Task.CompletedTask;
                });

                try
                {
                    await inner.Handle(
                        new RollbackCommand(),
                        (_, _) => Task.FromException<string>(failure),
                        token);
                }
                catch (ApplicationException)
                {
                    // The outer handler swallows the failure.
                }

                return "Success";
            },
            CancellationToken.None);

        var thrown = await Should.ThrowAsync<InvalidOperationException>(act);

        thrown.InnerException.ShouldBeSameAs(failure);
        unitOfWork.Commits.ShouldBe(0);
        unitOfWork.Rollbacks.ShouldBe(1);
        outcome.ShouldBe(false);
    }

    [Fact]
    public async Task Handle_AfterARolledBackUnitOfWork_TheNextOneCommits()
    {
        var failing = new FakeUnitOfWork();
        var sut = new UnitOfWorkBehavior<RollbackCommand, string>(failing);

        await Should.ThrowAsync<ApplicationException>(() => sut.Handle(
            new RollbackCommand(),
            (_, _) => Task.FromException<string>(new ApplicationException()),
            CancellationToken.None));

        var healthy = new FakeUnitOfWork();
        var next = new UnitOfWorkBehavior<RollbackCommand, string>(healthy);

        await next.Handle(
            new RollbackCommand(),
            (_, _) => Task.FromResult("Success"),
            CancellationToken.None);

        healthy.Commits.ShouldBe(1);
        healthy.Rollbacks.ShouldBe(0);
    }

    private sealed record RollbackCommand : IRequest<string>;

    // The first scope owns the transaction, the later ones participate.
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        private int _scopes;

        public int Commits { get; private set; }

        public int Rollbacks { get; private set; }

        public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IUnitOfWorkTransaction>(new Scope(this, _scopes++ == 0));

        private sealed class Scope(FakeUnitOfWork parent, bool isOwner) : IUnitOfWorkTransaction
        {
            public bool IsOwner => isOwner;

            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                parent.Commits++;
                return Task.CompletedTask;
            }

            public Task RollbackAsync(CancellationToken cancellationToken = default)
            {
                parent.Rollbacks++;
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
