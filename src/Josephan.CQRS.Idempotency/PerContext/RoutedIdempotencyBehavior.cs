using System.Diagnostics;
using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.Serialization;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency.PerContext;

// Picks the store of the current context, or the fallback, then runs IdempotencyBehavior on it.
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class RoutedIdempotencyBehavior<TCommand, TResponse>(IServiceProvider services)
    : ICommandPipelineBehavior<TCommand, TResponse>
    where TCommand : IRequest<TResponse>, IIdempotentCommandBase
{
    public Task<TResponse> Handle(
        TCommand request,
        RequestHandlerDelegate<TCommand, TResponse> next,
        CancellationToken cancellationToken)
    {
        // A [NoTransaction] command has no context of its own, even inside another command.
        var key = typeof(TCommand).IsDefined(typeof(NoTransactionAttribute), inherit: false)
            ? null
            : services.GetService<IUnitOfWorkContexts>()?.CurrentKey;

        var store = (key is null ? null : services.GetKeyedService<IIdempotencyStore>(key))
            ?? services.GetService<IIdempotencyStore>()
            ?? throw new InvalidOperationException(
                $"{typeof(TCommand).FullName} is idempotent, but no idempotency store takes it.");

        var behavior = new IdempotencyBehavior<TCommand, TResponse>(
            store,
            services.GetService<IIdempotencySerializer>() ?? new JsonIdempotencySerializer(),
            services.GetRequiredService<IdempotencyOptions>());

        return behavior.Handle(request, next, cancellationToken);
    }
}
