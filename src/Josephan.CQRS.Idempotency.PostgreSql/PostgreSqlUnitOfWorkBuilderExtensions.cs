using Josephan.CQRS.Idempotency.PostgreSql;
using Josephan.CQRS.UnitOfWork;
using Npgsql;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Adds a PostgreSQL idempotency store to a unit of work context.
/// </summary>
public static class PostgreSqlIdempotencyUnitOfWorkBuilderExtensions
{
    /// <summary>Stores the keys of this context in PostgreSQL. Use the database of the context.</summary>
    /// <param name="builder">The context.</param>
    /// <param name="connectionString">The connection string of that database.</param>
    /// <param name="configure">Store options.</param>
    /// <returns>The same builder.</returns>
    public static UnitOfWorkBuilder UsePostgresIdempotency(
        this UnitOfWorkBuilder builder,
        string connectionString,
        Action<PostgreSqlIdempotencyOptions>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return Add(builder, _ => NpgsqlDataSource.Create(connectionString), ownsDataSource: true, configure);
    }

    /// <summary>Stores the keys of this context in PostgreSQL. Use the database of the context.</summary>
    /// <param name="builder">The context.</param>
    /// <param name="dataSourceFactory">Returns the data source of that database.</param>
    /// <param name="configure">Store options.</param>
    /// <returns>The same builder.</returns>
    public static UnitOfWorkBuilder UsePostgresIdempotency(
        this UnitOfWorkBuilder builder,
        Func<IServiceProvider, NpgsqlDataSource> dataSourceFactory,
        Action<PostgreSqlIdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(dataSourceFactory);

        return Add(builder, dataSourceFactory, ownsDataSource: false, configure);
    }

    private static UnitOfWorkBuilder Add(
        UnitOfWorkBuilder builder,
        Func<IServiceProvider, NpgsqlDataSource> dataSourceFactory,
        bool ownsDataSource,
        Action<PostgreSqlIdempotencyOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new PostgreSqlIdempotencyOptions();
        configure?.Invoke(options);
        options.Validate();

        var key = builder.ContextKey;

        builder.UseIdempotencyStore((sp, accessor) => new PostgreSqlIdempotencyStore(
            accessor,
            sp.GetRequiredKeyedService<PostgreSqlStoreResources>(key),
            options,
            sp.GetRequiredService<TimeProvider>()));

        builder.Services.AddKeyedSingleton(
            key, (sp, _) => new PostgreSqlStoreResources(dataSourceFactory(sp), ownsDataSource));

        return builder;
    }
}
