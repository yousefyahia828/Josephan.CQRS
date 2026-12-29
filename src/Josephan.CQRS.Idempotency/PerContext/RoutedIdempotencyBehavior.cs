using System.Diagnostics;
using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency.PerContext;

// Picks the store of the current context, then runs IdempotencyBehavior on it.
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
        if (typeof(TCommand).IsDefined(typeof(NoTransactionAttribute), inherit: false))
        {
            throw new InvalidOperationException(
                $"{typeof(TCommand).FullName} is idempotent, so it cannot be marked [NoTransaction].");
        }

        var key = CurrentContext.Key!;

        var store = services.GetKeyedService<IIdempotencyStore>(key)
            ?? throw new InvalidOperationException(
                $"{typeof(TCommand).FullName} is idempotent, but {key} has no idempotency store.");

        var behavior = new IdempotencyBehavior<TCommand, TResponse>(
            store,
            services.GetRequiredService<IIdempotencySerializer>(),
            services.GetRequiredService<IdempotencyOptions>());

        return behavior.Handle(request, next, cancellationToken);
    }
}
