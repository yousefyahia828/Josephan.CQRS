using Shouldly;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Josephan.CQRS.UnitOfWork.UnitTests;

public sealed class UnitOfWorkBehaviorTests
{
    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly IUnitOfWorkTransaction _transaction =
        Substitute.For<IUnitOfWorkTransaction>();

    private UnitOfWorkBehavior<TestCommand, string> CreateSut()
    {
        _unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(_transaction);

        return new UnitOfWorkBehavior<TestCommand, string>(_unitOfWork);
    }

    [Fact]
    public async Task Handle_WhenHandlerSucceeds_CommitsTransaction()
    {
        // Arrange
        _transaction.IsOwner.Returns(true);

        var sut = CreateSut();
        var command = new TestCommand();

        // Act
        var result = await sut.Handle(
            command,
            (_, _) => Task.FromResult("Success"),
            CancellationToken.None);

        // Assert
        result.ShouldBe("Success");

        await _unitOfWork.Received(1)
            .BeginTransactionAsync(CancellationToken.None);

        await _transaction.Received(1)
            .CommitAsync(CancellationToken.None);

        await _transaction.DidNotReceive()
            .RollbackAsync(Arg.Any<CancellationToken>());

        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenHandlerThrows_RollsBackTransaction()
    {
        // Arrange
        _transaction.IsOwner.Returns(true);

        var sut = CreateSut();
        var command = new TestCommand();

        var exception = new InvalidOperationException("Handler failed");

        // Act
        var act = () => sut.Handle(
            command,
            (_, _) => Task.FromException<string>(exception),
            CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<InvalidOperationException>(act)).Message.ShouldBe("Handler failed");

        await _transaction.Received(1)
            .RollbackAsync(CancellationToken.None);

        await _transaction.DidNotReceive()
            .CommitAsync(Arg.Any<CancellationToken>());

        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenParticipantAndHandlerSucceeds_DoesNotCommit()
    {
        // Arrange
        _transaction.IsOwner.Returns(false);

        var sut = CreateSut();
        var command = new TestCommand();

        // Act
        var result = await sut.Handle(
            command,
            (_, _) => Task.FromResult("Success"),
            CancellationToken.None);

        // Assert
        result.ShouldBe("Success");

        await _transaction.DidNotReceive()
            .CommitAsync(Arg.Any<CancellationToken>());

        await _transaction.DidNotReceive()
            .RollbackAsync(Arg.Any<CancellationToken>());

        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenParticipantAndHandlerThrows_DoesNotRollback()
    {
        // Arrange
        _transaction.IsOwner.Returns(false);

        var sut = CreateSut();
        var command = new TestCommand();

        // Act
        var act = () => sut.Handle(
            command,
            (_, _) => Task.FromException<string>(
                new InvalidOperationException("Handler failed")),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);

        await _transaction.DidNotReceive()
            .CommitAsync(Arg.Any<CancellationToken>());

        await _transaction.DidNotReceive()
            .RollbackAsync(Arg.Any<CancellationToken>());

        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenBeginTransactionFails_DoesNotExecuteHandler()
    {
        // Arrange
        var exception = new InvalidOperationException("Transaction failed.");

        var unitOfWork = Substitute.For<IUnitOfWork>();

        unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

        var behavior = new UnitOfWorkBehavior<TestCommand, string>(unitOfWork);

        var handlerExecuted = false;

        // Act
        var act = () => behavior.Handle(
            new TestCommand(),
            (_, _) =>
            {
                handlerExecuted = true;
                return Task.FromResult("Success");
            },
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);

        handlerExecuted.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenCommitFails_PropagatesException()
    {
        // Arrange
        var exception = new InvalidOperationException("Commit failed.");

        var unitOfWork = Substitute.For<IUnitOfWork>();
        var transaction = Substitute.For<IUnitOfWorkTransaction>();

        transaction.IsOwner.Returns(true);

        unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(transaction);

        transaction
            .CommitAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

        var behavior = new UnitOfWorkBehavior<TestCommand, string>(unitOfWork);

        // Act
        var act = () => behavior.Handle(
            new TestCommand(),
            (_, _) => Task.FromResult("Success"),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);

        await transaction.Received(1)
            .CommitAsync(Arg.Any<CancellationToken>());

        await transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenHandlerSucceeds_DisposesTransaction()
    {
        // Arrange
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var transaction = Substitute.For<IUnitOfWorkTransaction>();

        transaction.IsOwner.Returns(true);

        unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(transaction);

        var behavior = new UnitOfWorkBehavior<TestCommand, string>(unitOfWork);

        // Act
        await behavior.Handle(
            new TestCommand(),
            (_, _) => Task.FromResult("Success"),
            CancellationToken.None);

        // Assert
        await transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenHandlerFails_DisposesTransaction()
    {
        // Arrange
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var transaction = Substitute.For<IUnitOfWorkTransaction>();

        transaction.IsOwner.Returns(true);

        unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(transaction);

        var behavior = new UnitOfWorkBehavior<TestCommand, string>(unitOfWork);

        // Act
        var act = () => behavior.Handle(
            new TestCommand(),
            (_, _) => Task.FromException<string>(
                new InvalidOperationException("Handler failed.")),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);

        await transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Handle_WhenHandlerFails_RollsBackBeforeDisposingTransaction()
    {
        // Arrange
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var transaction = Substitute.For<IUnitOfWorkTransaction>();

        transaction.IsOwner.Returns(true);

        unitOfWork
            .BeginTransactionAsync(Arg.Any<CancellationToken>())
            .Returns(transaction);

        var behavior = new UnitOfWorkBehavior<TestCommand, string>(unitOfWork);

        // Act
        var act = () => behavior.Handle(
            new TestCommand(),
            (_, _) => Task.FromException<string>(
                new InvalidOperationException("Handler failed.")),
            CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);

        Received.InOrder(() =>
        {
            transaction.RollbackAsync(Arg.Any<CancellationToken>());
            transaction.DisposeAsync();
        });
    }

    private sealed record TestCommand : ICommand<string>;
}