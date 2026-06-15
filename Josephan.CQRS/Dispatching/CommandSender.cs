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
        Type,
        Func<IServiceProvider, object, CancellationToken, Task<object>>> _genericCache = new();

    private static readonly MethodInfo _getRequiredServiceMethod =
        typeof(ServiceProviderServiceExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m =>
                m.Name == nameof(ServiceProviderServiceExtensions.GetRequiredService) &&
                m.IsGenericMethod &&
                m.GetParameters().Length == 1);

    private static readonly MethodInfo _convertTaskDefinition =
        typeof(CommandSender)
            .GetMethod(nameof(ConvertTask), BindingFlags.NonPublic | BindingFlags.Static)!;

    public Task Send(ICommand command)
    {
        return Send(command, default);
    }

    public Task Send(ICommand command, CancellationToken ct)
    {
        var commandType = command.GetType();

        var invoker = _voidCache.GetOrAdd(commandType, BuildVoidInvoker);

        return invoker(serviceProvider, command, ct);
    }

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command)
    {
        return Send(command, default);
    }

    public async Task<TResponse> Send<TResponse>(
        ICommand<TResponse> command,
        CancellationToken ct)
    {
        var commandType = command.GetType();

        var invoker = _genericCache.GetOrAdd(
            commandType,
            _ => BuildGenericInvoker<TResponse>(commandType));

        return (TResponse)await invoker(serviceProvider, command, ct);
    }

    private static Func<IServiceProvider, object, CancellationToken, Task>
        BuildVoidInvoker(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<>)
            .MakeGenericType(commandType);

        var handleMethod = handlerType.GetMethod(
            "Handle",
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var cmdParam = Expression.Parameter(typeof(object), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handlerResolve = Expression.Call(getServiceMethod, spParam);

        var handlerCast = Expression.Convert(handlerResolve, handlerType);
        var commandCast = Expression.Convert(cmdParam, commandType);

        var call = Expression.Call(handlerCast, handleMethod, commandCast, ctParam);

        return Expression.Lambda<
            Func<IServiceProvider, object, CancellationToken, Task>>(
                call,
                spParam,
                cmdParam,
                ctParam)
            .Compile();
    }


    private static Func<IServiceProvider, object, CancellationToken, Task<object>>
        BuildGenericInvoker<TResponse>(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<,>)
            .MakeGenericType(commandType, typeof(TResponse));

        var handleMethod = handlerType.GetMethod(
            "Handle",
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var convertTaskMethod = _convertTaskDefinition
            .MakeGenericMethod(typeof(TResponse));

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var cmdParam = Expression.Parameter(typeof(object), "cmd");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handlerResolve = Expression.Call(getServiceMethod, spParam);

        var handlerCast = Expression.Convert(handlerResolve, handlerType);
        var commandCast = Expression.Convert(cmdParam, commandType);

        var call = Expression.Call(handlerCast, handleMethod, commandCast, ctParam);

        var converted = Expression.Call(convertTaskMethod, call);

        return Expression.Lambda<
            Func<IServiceProvider, object, CancellationToken, Task<object>>>(
                converted,
                spParam,
                cmdParam,
                ctParam)
            .Compile();
    }

    private static async Task<object> ConvertTask<TResponse>(Task<TResponse> task)
    {
        return (object)(await task)!;
    }
}