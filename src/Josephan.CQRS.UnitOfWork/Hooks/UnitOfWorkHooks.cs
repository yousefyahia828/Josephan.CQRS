using System.Diagnostics;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Lets code that runs inside a unit of work be told how its transaction ended.
/// </summary>
/// <remarks>
/// Only the <see cref="UnitOfWorkBehavior{TRequest, TResponse}"/> that owns the transaction runs the callbacks.
/// Participating scopes add their callbacks to the owner's list. When the transaction is owned by code outside
/// the behavior, nobody can report its outcome and <see cref="IsActive"/> is <see langword="false"/>.
/// The callbacks are not durable: they are lost if the process stops.
/// </remarks>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class UnitOfWorkHooks
{
    private static readonly AsyncLocal<Registrations?> Current = new();

    /// <summary>
    /// Whether a unit of work is running that will execute callbacks when it ends.
    /// </summary>
    public static bool IsActive => Current.Value is { IsClosed: false };

    /// <summary>
    /// Registers a callback that runs after the current transaction ended. Its argument is
    /// <see langword="true"/> only when the commit succeeded. Exceptions thrown by it are traced and ignored.
    /// </summary>
    /// <param name="callback">The callback.</param>
    /// <exception cref="InvalidOperationException">No unit of work is active.</exception>
    public static void OnEnded(Func<bool, Task> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);

        if (Current.Value is not { } registrations || !registrations.TryAdd(callback))
        {
            throw new InvalidOperationException("No unit of work is active. Check IsActive first.");
        }
    }

    internal static void MarkRollbackOnly(Exception exception)
        => Current.Value?.MarkRollbackOnly(exception);

    internal static Registrations Start()
    {
        var registrations = new Registrations();
        Current.Value = registrations;
        return registrations;
    }

    [DebuggerStepThrough]
    [DebuggerNonUserCode]
    internal sealed class Registrations
    {
        private readonly List<Func<bool, Task>> _callbacks = [];
        private volatile bool _closed;

        private Exception? _failure;

        public bool IsClosed => _closed;

        // The first failure of a participating scope.
        public Exception? Failure => Volatile.Read(ref _failure);

        public void MarkRollbackOnly(Exception exception)
            => Interlocked.CompareExchange(ref _failure, exception, null);

        public bool TryAdd(Func<bool, Task> callback)
        {
            lock (_callbacks)
            {
                if (_closed)
                {
                    return false;
                }

                _callbacks.Add(callback);
                return true;
            }
        }

        public async Task EndAsync(bool committed)
        {
            lock (_callbacks)
            {
                _closed = true;
            }

            foreach (var callback in _callbacks)
            {
                try
                {
                    await callback(committed);
                }
                catch (Exception exception)
                {
                    // The transaction has already ended: a failing callback must not change the outcome.
                    Trace.TraceError("A unit of work callback failed: {0}", exception);
                }
            }
        }
    }
}
