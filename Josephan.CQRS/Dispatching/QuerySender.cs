using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;

namespace Josephan.CQRS.Dispatching;

[DebuggerStepThrough]
internal sealed class QuerySender(IServiceProvider serviceProvider) : IQuerySender
{
    private static readonly ConcurrentDictionary<Type, Func<object, object, CancellationToken, Task<object>>> _cache = new();

    private static readonly MethodInfo _convertTaskDefinition =
        typeof(QuerySender).GetMethod(nameof(ConvertTask), BindingFlags.NonPublic | BindingFlags.Static)!;

    public async Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken ct = default)
    {
        var queryType = query.GetType();
        var invoker = _cache.GetOrAdd(queryType, BuildInvoker<TResponse>);
        var handler = serviceProvider.GetRequiredService(
            typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResponse)));
        return (TResponse)await invoker(handler, query, ct);
    }

    private static Func<object, object, CancellationToken, Task<object>> BuildInvoker<TResponse>(Type queryType)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResponse));
        var handleMethod = handlerType.GetMethod("Handle", BindingFlags.Public | BindingFlags.Instance)!;
        var convertTask = _convertTaskDefinition.MakeGenericMethod(typeof(TResponse));

        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var queryParam = Expression.Parameter(typeof(object), "query");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(queryParam, queryType),
            ctParam);

        var converted = Expression.Call(convertTask, call);

        return Expression.Lambda<Func<object, object, CancellationToken, Task<object>>>(
            converted, handlerParam, queryParam, ctParam).Compile();
    }

    private static async Task<object> ConvertTask<TResponse>(Task<TResponse> task)
        => (await task)!;
}