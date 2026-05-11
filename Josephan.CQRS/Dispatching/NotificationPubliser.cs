using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
internal sealed class NotificationPubliser(IServiceProvider serviceProvider) : INotificationPublisher
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, Func<object, object, CancellationToken, Task> Invoker)> _cache = new();

    public async Task PublishAsync(INotification notification, CancellationToken ct = default)
    {
        var (handlerType, invoker) = _cache.GetOrAdd(notification.GetType(), BuildEntry);

        var handlers = serviceProvider.GetServices(handlerType);

        foreach (var handler in handlers)
            await invoker(handler!, notification, ct);
    }

    private static (Type, Func<object, object, CancellationToken, Task>) BuildEntry(Type notificationType)
    {
        var handlerType = typeof(INotificationHandler<>).MakeGenericType(notificationType);
        var handleMethod = handlerType.GetMethod("Handle", BindingFlags.Public | BindingFlags.Instance)!;

        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var notificationParam = Expression.Parameter(typeof(object), "notification");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(notificationParam, notificationType),
            ctParam);

        var invoker = Expression.Lambda<Func<object, object, CancellationToken, Task>>(
            call, handlerParam, notificationParam, ctParam).Compile();

        return (handlerType, invoker);
    }
}