namespace Josephan.CQRS.Decorators;

internal sealed class CommandHandlerPipelineDecorator<TCommand>
    : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private readonly RequestHandlerDelegate<TCommand, Unit> _pipeline;

    public CommandHandlerPipelineDecorator(
        ICommandHandler<TCommand> inner,
        IEnumerable<IPipelineBehavior<TCommand, Unit>> behaviors)
    {
        _pipeline = PipelineBuilder.Build(
            behaviors,
            async (req, token) =>
            {
                await inner.Handle(req, token);
                return Unit.Value;
            });
    }

    public Task Handle(TCommand command, CancellationToken ct = default)
        => _pipeline(command, ct);
}


internal sealed class CommandHandlerPipelineDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IEnumerable<IPipelineBehavior<TCommand, TResponse>> behaviors)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly RequestHandlerDelegate<TCommand, TResponse> _pipeline = PipelineBuilder.Build(
            behaviors,
            (req, token) => inner.Handle(req, token));

    public Task<TResponse> Handle(
        TCommand command,
        CancellationToken ct = default)
        => _pipeline(command, ct);
}