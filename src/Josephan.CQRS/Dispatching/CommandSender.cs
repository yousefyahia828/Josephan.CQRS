using Josephan.CQRS.Dispatching.Shared;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class CommandSender(IServiceProvider serviceProvider) : ICommandSender
{
    private static readonly ConcurrentDictionary<
        Type,
        Func<IServiceProvider, object, CancellationToken, Task>> _voidCache = new();

    private static readonly ConcurrentDictionary<
        CacheKey,
        object> _genericCache = new();

    private static readonly MethodInfo _getRequiredServiceMethod =
        typeof(ServiceProviderServiceExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m =>
                m.Name == nameof(ServiceProviderServiceExtensions.GetRequiredService) &&
                m.IsGenericMethod &&
                m.GetParameters().Length == 1);

    public Task Send(ICommand command, CancellationToken ct)
    {
        var commandType = command.GetType();

        var invoker = _voidCache.GetOrAdd(
            commandType,
            BuildVoidInvoker);

        return invoker(serviceProvider, command, ct);
    }

    public Task<TResponse> Send<TResponse>(
        ICommand<TResponse> command,
        CancellationToken ct)
    {
        var commandType = command.GetType();

        var key = new CacheKey(
            commandType,
            typeof(TResponse));

        var cached = _genericCache.GetOrAdd(
            key,
            static k => BuildGenericInvoker<TResponse>(k.RequestType));

        var invoker =
            (Func<IServiceProvider,
                  ICommand<TResponse>,
                  CancellationToken,
                  Task<TResponse>>)cached;

        var task = invoker(
            serviceProvider,
            command,
            ct);

        return task.IsCompletedSuccessfully
            ? task
            : Awaited(task);

        static async Task<TResponse> Awaited(Task<TResponse> t)
            => await t;
    }

    private static Func<IServiceProvider, object, CancellationToken, Task>
        BuildVoidInvoker(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<>)
            .MakeGenericType(commandType);

        var handleMethod = handlerType.GetMethod(
            nameof(ICommandHandler<ICommand>.Handle),
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var cmdParam = Expression.Parameter(typeof(object), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handler = Expression.Call(getServiceMethod, spParam);

        var handlerCast = Expression.Convert(handler, handlerType);
        var commandCast = Expression.Convert(cmdParam, commandType);

        var call = Expression.Call(
            handlerCast,
            handleMethod,
            commandCast,
            ctParam);

        return Expression.Lambda<
            Func<IServiceProvider, object, CancellationToken, Task>>(
            call,
            spParam,
            cmdParam,
            ctParam)
            .Compile();
    }

    private static Func<
        IServiceProvider,
        ICommand<TResponse>,
        CancellationToken,
        Task<TResponse>>
        BuildGenericInvoker<TResponse>(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<,>)
            .MakeGenericType(commandType, typeof(TResponse));

        var handleMethod = handlerType.GetMethod(
            nameof(ICommandHandler<ICommand<TResponse>, TResponse>.Handle),
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var cmdParam = Expression.Parameter(typeof(ICommand<TResponse>), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handler = Expression.Call(getServiceMethod, spParam);

        var handlerCast = Expression.Convert(handler, handlerType);
        var commandCast = Expression.Convert(cmdParam, commandType);

        var call = Expression.Call(
            handlerCast,
            handleMethod,
            commandCast,
            ctParam);

        return Expression.Lambda<
            Func<IServiceProvider,
                 ICommand<TResponse>,
                 CancellationToken,
                 Task<TResponse>>>(
            call,
            spParam,
            cmdParam,
            ctParam)
            .Compile();
    }
}