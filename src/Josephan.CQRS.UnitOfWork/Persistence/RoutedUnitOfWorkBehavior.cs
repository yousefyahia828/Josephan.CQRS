using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Josephan.CQRS.UnitOfWork;

// Picks the unit of work of the command's context, then runs UnitOfWorkBehavior on it.
[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class RoutedUnitOfWorkBehavior<TRequest, TResponse>(
    CommandContextMap map,
    IServiceProvider services)
    : ICommandPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        // Leaves the current context in place for nested commands.
        if (typeof(TRequest).IsDefined(typeof(NoTransactionAttribute), inherit: false))
        {
            return await next(request, cancellationToken);
        }

        var key = map.Find(typeof(TRequest));
        var outer = CurrentContext.Key;

        if (outer is not null && !outer.Equals(key))
        {
            throw new InvalidOperationException(
                $"{typeof(TRequest).FullName} belongs to {key}, but a unit of work of {outer} is running. " +
                "A command cannot call another persistence context.");
        }

        var behavior = new UnitOfWorkBehavior<TRequest, TResponse>(
            services.GetRequiredKeyedService<IUnitOfWork>(key));

        var frame = CurrentContext.Enter(key);

        try
        {
            return await behavior.Handle(request, next, cancellationToken);
        }
        finally
        {
            frame.Close();
        }
    }
}

internal static class CurrentContext
{
    private static readonly AsyncLocal<Frame?> Current = new();

    public static object? Key => Current.Value is { IsClosed: false } frame ? frame.Key : null;

    // The value is restored when the calling async method returns.
    public static Frame Enter(object key) => Current.Value = new Frame(key);

    internal sealed class Frame(object key)
    {
        private volatile bool _closed;

        public object Key { get; } = key;

        // Work started by a handler and still running later must not see the context.
        public bool IsClosed => _closed;

        public void Close() => _closed = true;
    }
}
