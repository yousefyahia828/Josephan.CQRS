using System.Collections.Concurrent;

namespace Josephan.CQRS.Decorators;

internal sealed class CommandHandlerPipelineDecorator<TCommand> : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private static readonly ConcurrentDictionary<Type, Func<RequestHandlerDelegate<TCommand, Unit>, RequestHandlerDelegate<TCommand, Unit>>> _chainCache = new();

    private readonly RequestHandlerDelegate<TCommand, Unit> _pipeline;

    public CommandHandlerPipelineDecorator(
        ICommandHandler<TCommand> inner,
        IEnumerable<IPipelineBehavior<TCommand, Unit>> behaviors)
    {
        var buildChain = _chainCache.GetOrAdd(typeof(TCommand), _ =>
        {
            var array = behaviors as IPipelineBehavior<TCommand, Unit>[] ?? [.. behaviors];
            return innerDelegate => PipelineBuilder.Build(array, innerDelegate);
        });

        _pipeline = buildChain(async (req, token) =>
        {
            await inner.Handle(req, token);
            return Unit.Value;
        });
    }

    public Task Handle(TCommand command, CancellationToken ct = default)
        => _pipeline(command, ct);
}

internal sealed class CommandHandlerPipelineDecorator<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private static readonly ConcurrentDictionary<Type, Func<RequestHandlerDelegate<TCommand, TResponse>, RequestHandlerDelegate<TCommand, TResponse>>> _chainCache = new();

    private readonly RequestHandlerDelegate<TCommand, TResponse> _pipeline;

    public CommandHandlerPipelineDecorator(
        ICommandHandler<TCommand, TResponse> inner,
        IEnumerable<IPipelineBehavior<TCommand, TResponse>> behaviors)
    {
        var buildChain = _chainCache.GetOrAdd(typeof(TCommand), _ =>
        {
            var array = behaviors as IPipelineBehavior<TCommand, TResponse>[] ?? [.. behaviors];
            return innerDelegate => PipelineBuilder.Build(array, innerDelegate);
        });

        _pipeline = buildChain((req, token) => inner.Handle(req, token));
    }

    public Task<TResponse> Handle(TCommand command, CancellationToken ct = default)
        => _pipeline(command, ct);
}