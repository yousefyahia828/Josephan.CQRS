using Shouldly;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Josephan.CQRS.UnitOfWork.UnitTests;

public sealed class UnitOfWorkHooksTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _transaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly List<bool> _outcomes = [];

    public UnitOfWorkHooksTests()
    {
        _transaction.IsOwner.Returns(true);
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_transaction);
    }

    private Task<string> Run(Func<Task<string>> handler)
        => new UnitOfWorkBehavior<TestCommand, string>(_unitOfWork)
            .Handle(new TestCommand(), (_, _) => handler(), CancellationToken.None);

    private Task<string> Register()
    {
        UnitOfWorkHooks.OnEnded(committed =>
        {
            _outcomes.Add(committed);
            return Task.CompletedTask;
        });

        return Task.FromResult("ok");
    }

    [Fact]
    public async Task Commit_ReportsTrue()
    {
        await Run(Register);

        _outcomes.ShouldBe(new[] { true });
        UnitOfWorkHooks.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task HandlerFailure_ReportsFalse()
    {
        var act = () => Run(async () =>
        {
            await Register();
            throw new InvalidOperationException("boom");
        });

        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldBe("boom");
        _outcomes.ShouldBe(new[] { false });
    }

    [Fact]
    public async Task CommitFailure_ReportsFalse()
    {
        _transaction.CommitAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("commit"));

        var act = () => Run(Register);

        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldBe("commit");
        _outcomes.ShouldBe(new[] { false });
    }

    [Fact]
    public async Task RollbackFailure_KeepsTheOriginalException()
    {
        _transaction.RollbackAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("rollback"));

        var act = () => Run(() => throw new InvalidOperationException("boom"));

        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldBe("boom");
    }

    [Fact]
    public async Task ParticipatingScope_LeavesCallbacksToTheOwner()
    {
        var participant = Substitute.For<IUnitOfWorkTransaction>();
        _unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(_transaction, participant);

        await Run(async () =>
        {
            await Run(Register);
            _outcomes.ShouldBeEmpty();
            return "ok";
        });

        _outcomes.ShouldBe(new[] { true });
    }

    [Fact]
    public async Task ExternalTransaction_IsNotActive()
    {
        _transaction.IsOwner.Returns(false);
        var active = true;

        await Run(() =>
        {
            active = UnitOfWorkHooks.IsActive;
            return Task.FromResult("ok");
        });

        active.ShouldBeFalse();
    }

    [Fact]
    public async Task FailingCallback_DoesNotFailTheCommand()
    {
        var result = await Run(() =>
        {
            UnitOfWorkHooks.OnEnded(_ => throw new InvalidOperationException("callback"));
            return Task.FromResult("ok");
        });

        result.ShouldBe("ok");
    }

    private sealed record TestCommand : ICommand<string>;
}
