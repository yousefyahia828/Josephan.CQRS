using System.Diagnostics;
using Josephan.CQRS.Idempotency.PostgreSql;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Extension methods that select the PostgreSQL store.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class PostgreSqlIdempotencyBuilderExtensions
{
    /// <summary>
    /// Stores idempotency keys in PostgreSQL, using a connection string. The store creates its own connection pool.
    /// </summary>
    /// <param name="builder">The idempotency builder.</param>
    /// <param name="connectionString">The PostgreSQL connection string.</param>
    /// <param name="configure">Optional settings for the schema, table and cleanup.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentException">A schema or table name is not a valid identifier.</exception>
    /// <exception cref="InvalidOperationException">A store was already selected.</exception>
    public static IdempotencyBuilder UsePostgresFallback(
        this IdempotencyBuilder builder,
        string connectionString,
        Action<PostgreSqlIdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var options = CreateOptions(configure);

        return Register(builder, _ => NpgsqlDataSource.Create(connectionString), ownsDataSource: true, options);
    }

    /// <summary>
    /// Stores idempotency keys in PostgreSQL, using a data source you provide, for example the one already
    /// registered in your application. The store does not dispose it.
    /// </summary>
    /// <param name="builder">The idempotency builder.</param>
    /// <param name="dataSourceFactory">Returns the data source to use.</param>
    /// <param name="configure">Optional settings for the schema, table and cleanup.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentException">A schema or table name is not a valid identifier.</exception>
    /// <exception cref="InvalidOperationException">A store was already selected.</exception>
    public static IdempotencyBuilder UsePostgresFallback(
        this IdempotencyBuilder builder,
        Func<IServiceProvider, NpgsqlDataSource> dataSourceFactory,
        Action<PostgreSqlIdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(dataSourceFactory);

        var options = CreateOptions(configure);

        return Register(builder, dataSourceFactory, ownsDataSource: false, options);
    }

    // The store is scoped so that it sees the transaction of the current scope.
    private static IdempotencyBuilder Register(
        IdempotencyBuilder builder,
        Func<IServiceProvider, NpgsqlDataSource> dataSourceFactory,
        bool ownsDataSource,
        PostgreSqlIdempotencyOptions options)
    {
        builder.UseFallbackStore(
            sp => new PostgreSqlIdempotencyStore(
                sp.GetService<IDbTransactionAccessor>() ?? throw new InvalidOperationException(
                    "The PostgreSQL store needs an IDbTransactionAccessor, and none is registered. " +
                    "If this database belongs to a unit of work context, choose the store on that context " +
                    "with UsePostgresIdempotency(...). Otherwise, register your own IDbTransactionAccessor."),
                sp.GetRequiredService<PostgreSqlStoreResources>(),
                options,
                sp.GetRequiredService<TimeProvider>()),
            ServiceLifetime.Scoped);

        builder.Services.AddSingleton(sp => new PostgreSqlStoreResources(dataSourceFactory(sp), ownsDataSource));

        return builder;
    }

    private static PostgreSqlIdempotencyOptions CreateOptions(Action<PostgreSqlIdempotencyOptions>? configure)
    {
        var options = new PostgreSqlIdempotencyOptions();

        configure?.Invoke(options);
        options.Validate();

        return options;
    }
}
