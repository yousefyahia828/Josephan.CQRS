using Josephan.CQRS.Dispatching.Shared;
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
        CacheKey, object> _cache = new();

    private static readonly MethodInfo _getRequiredServiceMethod =
        typeof(ServiceProviderServiceExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m =>
                m.Name == nameof(ServiceProviderServiceExtensions.GetRequiredService) &&
                m.IsGenericMethod &&
                m.GetParameters().Length == 1);

    public Task<TResponse> Send<TResponse>(
        IQuery<TResponse> query,
        CancellationToken ct)
    {
        var queryType = query.GetType();
        var key = new CacheKey(queryType, typeof(TResponse));

        var cached = _cache.GetOrAdd(
            key,
            static k => BuildInvoker<TResponse>(k.RequestType));

        var invoker = (Func<IServiceProvider, IQuery<TResponse>, CancellationToken, Task<TResponse>>)cached;

        var task = invoker(serviceProvider, query, ct);

        return task.IsCompletedSuccessfully ?
            task :
            Awaited(task);

        static async Task<TResponse> Awaited(Task<TResponse> t)
            => await t;
    }

    private static Func<IServiceProvider, IQuery<TResponse>, CancellationToken, Task<TResponse>>
        BuildInvoker<TResponse>(Type queryType)
    {
        var handlerType = typeof(IQueryHandler<,>)
            .MakeGenericType(queryType, typeof(TResponse));

        var handleMethod = handlerType.GetMethod(
            nameof(IQueryHandler<IQuery<TResponse>, TResponse>.Handle),
            BindingFlags.Public | BindingFlags.Instance)!;

        var getServiceMethod = _getRequiredServiceMethod
            .MakeGenericMethod(handlerType);

        var spParam = Expression.Parameter(typeof(IServiceProvider), "sp");
        var queryParam = Expression.Parameter(typeof(IQuery<TResponse>), "query");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        var handler = Expression.Call(getServiceMethod, spParam);
        var handlerCast = Expression.Convert(handler, handlerType);
        var queryCast = Expression.Convert(queryParam, queryType);

        var call = Expression.Call(handlerCast, handleMethod, queryCast, ctParam);

        return Expression.Lambda<
            Func<IServiceProvider, IQuery<TResponse>, CancellationToken, Task<TResponse>>>(
                call,
                spParam,
                queryParam,
                ctParam)
            .Compile();
    }
}