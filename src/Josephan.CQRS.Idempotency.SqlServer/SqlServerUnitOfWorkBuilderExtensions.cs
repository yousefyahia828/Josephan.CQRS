using Josephan.CQRS.Idempotency.SqlServer;
using Josephan.CQRS.UnitOfWork;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Adds a SQL Server idempotency store to a unit of work context.
/// </summary>
public static class SqlServerIdempotencyUnitOfWorkBuilderExtensions
{
    /// <summary>Stores the keys of this context in SQL Server. Use the database of the context.</summary>
    /// <param name="builder">The context.</param>
    /// <param name="connectionString">The connection string of that database.</param>
    /// <param name="configure">Store options.</param>
    /// <returns>The same builder.</returns>
    public static UnitOfWorkBuilder UseSqlServerIdempotency(
        this UnitOfWorkBuilder builder,
        string connectionString,
        Action<SqlServerIdempotencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var options = new SqlServerIdempotencyOptions();
        configure?.Invoke(options);
        options.Validate();

        var key = builder.ContextKey;

        builder.UseIdempotencyStore((sp, accessor) => new SqlServerIdempotencyStore(
            accessor,
            sp.GetRequiredKeyedService<SqlServerStoreResources>(key),
            options,
            sp.GetRequiredService<TimeProvider>()));

        builder.Services.AddKeyedSingleton(key, (_, _) => new SqlServerStoreResources(connectionString));

        return builder;
    }
}
