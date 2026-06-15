using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class QuerySender(IServiceProvider serviceProvider) : IQuerySender
{
    private static readonly ConcurrentDictionary<
        Type,
        Func<IServiceProvider, object, CancellationToken, Task<object>>> _cache = new();

    private static readonly MethodInfo _getRequiredServiceMethod =
        typeof(ServiceProviderServiceExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m =>
                m.Name == nameof(ServiceProviderServiceExtensions.GetRequiredService) &&
                m.IsGenericMethod &&
                m.GetParameters().Length == 1);

    private static readonly MethodInfo _convertTaskDefinition =
        typeof(QuerySender).GetMethod(
            nameof(ConvertTask),
            BindingFlags.NonPublic | BindingFlags.Static)!;

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query)
    {
        return Send(query, default);
    }

    public async Task<TResponse> Send<TResponse>(
        IQuery<TResponse> query,
        CancellationToken ct)
    {
        var queryType = query.GetType();

        var invoker = _cache.GetOrAdd(
            queryType,
            _ => BuildInvoker<TResponse>(queryType));

        return (TResponse)await invoker(serviceProvider, query, ct);
    }

    private static Func<IServiceProvider, object, CancellationToken, Task<object>>
        BuildInvoker<TResponse>(Type queryType)
    {
        var handlerType = typeof(IQueryHandler<,>)
            .MakeGenericType(queryType, typeof(TResponse));

        var handleMethod = handlerType.GetMethod(
            "Handle",
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var convertTaskMethod = _convertTaskDefinition
            .MakeGenericMethod(typeof(TResponse));

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var queryParam = Expression.Parameter(typeof(object), "query");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handlerResolve = Expression.Call(getServiceMethod, spParam);

        var handlerCast = Expression.Convert(handlerResolve, handlerType);
        var queryCast = Expression.Convert(queryParam, queryType);

        var call = Expression.Call(handlerCast, handleMethod, queryCast, ctParam);

        var converted = Expression.Call(convertTaskMethod, call);

        return Expression.Lambda<
            Func<IServiceProvider, object, CancellationToken, Task<object>>>(
                converted,
                spParam,
                queryParam,
                ctParam)
            .Compile();
    }

    private static async Task<object> ConvertTask<TResponse>(Task<TResponse> task)
        => (object)(await task)!;
}