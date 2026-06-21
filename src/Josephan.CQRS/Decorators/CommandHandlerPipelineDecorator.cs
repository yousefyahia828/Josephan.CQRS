using System.Diagnostics;

namespace Josephan.CQRS.Decorators;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class CommandHandlerPipelineDecorator<TCommand>
    : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private readonly RequestHandlerDelegate<TCommand, Unit> _pipeline;

    public CommandHandlerPipelineDecorator(
        ICommandHandler<TCommand> inner,
        IEnumerable<IPipelineBehavior<TCommand, Unit>> behaviors)
    {
        var filtered = behaviors
            .Where(b => b is not IQueryBehaviorMarker)
            .ToArray();

        _pipeline = PipelineBuilder.Build(
            filtered,
            async (req, token) =>
            {
                await inner.Handle(req, token);
                return Unit.Value;
            });
    }

    public Task Handle(TCommand command, CancellationToken ct)
        => _pipeline(command, ct);
}

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class CommandHandlerPipelineDecorator<TCommand, TResponse>
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly RequestHandlerDelegate<TCommand, TResponse> _pipeline;

    public CommandHandlerPipelineDecorator(
        ICommandHandler<TCommand, TResponse> inner,
        IEnumerable<IPipelineBehavior<TCommand, TResponse>> behaviors)
    {
        var filtered = behaviors
            .Where(b => b is not IQueryBehaviorMarker)
            .ToArray();

        _pipeline = PipelineBuilder.Build(
            filtered,
            (req, token) => inner.Handle(req, token));
    }

    public Task<TResponse> Handle(
        TCommand command,
        CancellationToken ct)
        => _pipeline(command, ct);
}