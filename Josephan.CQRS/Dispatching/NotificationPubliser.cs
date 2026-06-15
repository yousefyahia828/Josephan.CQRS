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
    private static readonly ConcurrentDictionary<
        Type,
        Func<object, object, CancellationToken, Task>> _cache = new();

    public Task PublishAsync(INotification notification)
    {
        return PublishAsync(notification, default);
    }

    public async Task PublishAsync(INotification notification, CancellationToken ct)
    {
        var notificationType = notification.GetType();

        var invoker = _cache.GetOrAdd(notificationType, BuildInvoker);

        var handlerType = typeof(INotificationHandler<>)
            .MakeGenericType(notificationType);

        var handlers = serviceProvider.GetServices(handlerType);

        List<Task> tasks = [];

        foreach (var handler in handlers)
        {
            tasks.Add(invoker(handler!, notification, ct));
        }

        await Task.WhenAll(tasks);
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