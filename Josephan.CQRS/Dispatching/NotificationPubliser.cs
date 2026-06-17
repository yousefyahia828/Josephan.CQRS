using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

/// <summary>
/// Specifies the strategy used to publish notifications to registered handlers.
/// </summary>
public enum NotificationPublishingStrategy
{
    /// <summary>
    /// Handlers are executed sequentially (one after another).
    /// Preserves execution order.
    /// </summary>
    Sequential,

    /// <summary>
    /// Handlers are executed in parallel for improved throughput.
    /// Order of execution is not guaranteed.
    /// </summary>
    Paralell
}

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class NotificationPublisher(IServiceProvider serviceProvider) : INotificationPublisher
{
    private const string FailedPublishingMessage = "One or more handlers failed";

    private static readonly ConcurrentDictionary<
        Type,
        Func<object, object, CancellationToken, Task>> _cache = new();


    public async Task PublishAsync(
        INotification notification,
        NotificationPublishingStrategy publishingStrategy = NotificationPublishingStrategy.Sequential,
        CancellationToken ct = default)
    {
        var notificationType = notification.GetType();
        var invoker = _cache.GetOrAdd(notificationType, BuildInvoker);

        var handlerType = typeof(INotificationHandler<>)
            .MakeGenericType(notificationType);

        IEnumerable<object?> handlers = serviceProvider.GetServices(handlerType);

        if (handlers is ICollection<object> c && c.Count == 1)
        {
            await invoker(c, notification, ct);
            return;
        }

        if (publishingStrategy == NotificationPublishingStrategy.Sequential)
        {
            List<Exception>? exceptions = null;

            foreach (var handler in handlers)
            {
                try
                {
                    await invoker(handler!, notification, ct);
                }
                catch (Exception ex)
                {
                    (exceptions ??= []).Add(ex);
                }
            }

            if (exceptions is not null)
                throw new AggregateException(FailedPublishingMessage, exceptions);

            return;
        }

        var concurrentExceptions = new ConcurrentBag<Exception>();

        await Parallel.ForEachAsync(
            handlers.ToArray(),
            ct,
            async (handler, token) =>
            {
                try
                {
                    await invoker(handler!, notification, token);
                }
                catch (Exception ex)
                {
                    concurrentExceptions.Add(ex);
                }
            });

        if (!concurrentExceptions.IsEmpty)
            throw new AggregateException(FailedPublishingMessage, concurrentExceptions);
    }

    private static Func<object, object, CancellationToken, Task>
        BuildInvoker(Type notificationType)
    {
        var handlerType = typeof(INotificationHandler<>)
            .MakeGenericType(notificationType);

        var handleMethod = handlerType.GetMethod(
            "Handle",
            BindingFlags.Public | BindingFlags.Instance)!;

        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var notificationParam = Expression.Parameter(typeof(object), "notification");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(notificationParam, notificationType),
            ctParam);

        return Expression.Lambda<Func<object, object, CancellationToken, Task>>(
                call,
                handlerParam,
                notificationParam,
                ctParam)
            .Compile();
    }
}