namespace Josephan.CQRS.Idempotency;

/// <summary>
/// A command without a result that is executed at most once per <see cref="IIdempotentCommandBase.CommandId"/>.
/// </summary>
public interface IIdempotentCommand : IIdempotentCommandBase, ICommand;

/// <summary>
/// A command with a result that is executed at most once per <see cref="IIdempotentCommandBase.CommandId"/>.
/// Retries receive the stored result instead of running the handler again.
/// </summary>
/// <typeparam name="TResponse">The type of the result. It must be serializable by the configured <see cref="IIdempotencySerializer"/>.</typeparam>
public interface IIdempotentCommand<TResponse> : IIdempotentCommandBase, ICommand<TResponse>;
