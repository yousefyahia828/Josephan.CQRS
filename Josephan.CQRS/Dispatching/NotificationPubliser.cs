using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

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

        var handlers = serviceProvider
            .GetServices(handlerType)
            .Where(h => h is not null)
            .Cast<object>()
            .ToList();

        if (handlers.Count == 1)
        {
            try
            {
                await invoker(handlers[0], notification, ct);
            }
            catch (Exception ex)
            {
                throw new BroadcastFailedException(
                    FailedPublishingMessage,
                    new TypedException(handlers[0].GetType(), ex));
            }

            return;
        }

        if (publishingStrategy == NotificationPublishingStrategy.Sequential)
        {
            List<TypedException>? exceptions = null;

            foreach (var handler in handlers)
            {
                try
                {
                    await invoker(handler, notification, ct);
                }
                catch (Exception ex)
                {
                    exceptions ??= [];

                    exceptions.Add(new TypedException(handler.GetType(), ex));
                }
            }

            if (exceptions is not null)
                throw new BroadcastFailedException(FailedPublishingMessage, [.. exceptions]);

            return;
        }

        var concurrentExceptions = new ConcurrentBag<TypedException>();

        await Parallel.ForEachAsync(
            handlers.ToArray(),
            ct,
            async (handler, token) =>
            {
                try
                {
                    await invoker(handler, notification, token);
                }
                catch (Exception ex)
                {
                    concurrentExceptions.Add(new TypedException(handler.GetType(), ex));
                }
            });

        if (!concurrentExceptions.IsEmpty)
            throw new BroadcastFailedException(FailedPublishingMessage, [.. concurrentExceptions]);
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