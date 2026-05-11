using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
internal sealed class CommandSender(IServiceProvider serviceProvider) : ICommandSender
{
    private static readonly ConcurrentDictionary<Type, Func<object, object, CancellationToken, Task>> _voidCache = new();
    private static readonly ConcurrentDictionary<Type, Func<object, object, CancellationToken, Task<object>>> _genericCache = new();

    private static readonly MethodInfo _convertTaskDefinition =
        typeof(CommandSender).GetMethod(nameof(ConvertTask), BindingFlags.NonPublic | BindingFlags.Static)!;


    public Task Send(ICommand command, CancellationToken ct = default)
    {
        var commandType = command.GetType();

        var invoker = _voidCache.GetOrAdd(commandType, BuildVoidInvoker);

        var handlerType = typeof(ICommandHandler<>).MakeGenericType(commandType);
        var handler = serviceProvider.GetRequiredService(handlerType);

        return invoker(handler, command, ct);
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken ct = default)
    {
        var commandType = command.GetType();

        var invoker = _genericCache.GetOrAdd(
            commandType,
            _ => BuildGenericInvoker<TResponse>(commandType));

        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResponse));
        var handler = serviceProvider.GetRequiredService(handlerType);

        return (TResponse)await invoker(handler, command, ct);
    }


    private static Func<object, object, CancellationToken, Task> BuildVoidInvoker(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(commandType);
        var handleMethod = handlerType.GetMethod("Handle", BindingFlags.Public | BindingFlags.Instance)!;

        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var cmdParam = Expression.Parameter(typeof(object), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(cmdParam, commandType),
            ctParam);

        return Expression.Lambda<Func<object, object, CancellationToken, Task>>(
            call,
            handlerParam,
            cmdParam,
            ctParam
        ).Compile();
    }


    private static Func<object, object, CancellationToken, Task<object>> BuildGenericInvoker<TResponse>(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResponse));
        var handleMethod = handlerType.GetMethod("Handle", BindingFlags.Public | BindingFlags.Instance)!;

        var convertTask = _convertTaskDefinition.MakeGenericMethod(typeof(TResponse));

        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var cmdParam = Expression.Parameter(typeof(object), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(cmdParam, commandType),
            ctParam);

        var converted = Expression.Call(convertTask, call);

        return Expression.Lambda<Func<object, object, CancellationToken, Task<object>>>(
            converted,
            handlerParam,
            cmdParam,
            ctParam
        ).Compile();
    }

    private static async Task<object> ConvertTask<TResponse>(Task<TResponse> task)
        => (await task)!;
}