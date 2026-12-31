using System.Diagnostics;
using Josephan.CQRS.Idempotency.SqlServer;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Selects SQL Server as the idempotency store.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class SqlServerIdempotencyBuilderExtensions
{
    /// <summary>Stores idempotency keys in SQL Server.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="connectionString">The connection string of the business database.</param>
    /// <param name="configure">Optional settings.</param>
    /// <returns>The same builder.</returns>
    public static IdempotencyBuilder UseSqlServerFallback(
        this IdempotencyBuilder builder,
        string connectionString,
        Action<SqlServerIdempotencyOptions>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return builder.UseSqlServerFallback(_ => connectionString, configure);
    }

    /// <summary>Stores idempotency keys in SQL Server.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="connectionStringFactory">Returns the connection string of the business database.</param>
    /// <param name="configure">Optional settings.</param>
    /// <returns>The same builder.</returns>
    public static IdempotencyBuilder UseSqlServerFallback(
        this IdempotencyBuilder builder,
        Func<IServiceProvider, string> connectionStringFactory,
        Action<SqlServerIdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(connectionStringFactory);

        var options = new SqlServerIdempotencyOptions();
        configure?.Invoke(options);
        options.Validate();

        // The store is scoped so that it sees the transaction of the current scope.
        builder.UseFallbackStore(
            sp => new SqlServerIdempotencyStore(
                sp.GetService<IDbTransactionAccessor>() ?? throw new InvalidOperationException(
                    "The SQL Server store needs an IDbTransactionAccessor, and none is registered. " +
                    "If this database belongs to a unit of work context, choose the store on that context " +
                    "with UseSqlServerIdempotency(...). Otherwise, register your own IDbTransactionAccessor."),
                sp.GetRequiredService<SqlServerStoreResources>(),
                options,
                sp.GetRequiredService<TimeProvider>()),
            ServiceLifetime.Scoped);

        builder.Services.AddSingleton(sp => new SqlServerStoreResources(connectionStringFactory(sp)));

        return builder;
    }
}
