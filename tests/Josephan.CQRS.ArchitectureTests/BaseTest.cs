using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Josephan.CQRS.Idempotency.Behaviors;
using Josephan.CQRS.Idempotency.PostgreSql;
using Josephan.CQRS.Idempotency.SqlServer;
using Josephan.CQRS.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using Assembly = System.Reflection.Assembly;

namespace Josephan.CQRS.ArchitectureTests;

public abstract class BaseTest
{
    protected static readonly Assembly CoreAssembly = typeof(ISender).Assembly;
    protected static readonly Assembly UnitOfWorkAssembly = typeof(UnitOfWorkBehavior<,>).Assembly;
    protected static readonly Assembly IdempotencyAssembly = typeof(IdempotencyBehavior<,>).Assembly;
    protected static readonly Assembly PostgreSqlAssembly = typeof(PostgreSqlIdempotencyOptions).Assembly;
    protected static readonly Assembly EntityFrameworkAssembly =
        typeof(EntityFrameworkUnitOfWorkServiceCollectionExtensions).Assembly;

    protected static readonly Assembly AspNetCoreAssembly =
        typeof(IdempotencyExceptionHandlerServiceCollectionExtensions).Assembly;

    protected static readonly Assembly SqlServerAssembly = typeof(SqlServerIdempotencyOptions).Assembly;

    protected static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            CoreAssembly,
            UnitOfWorkAssembly,
            IdempotencyAssembly,
            PostgreSqlAssembly,
            EntityFrameworkAssembly,
            AspNetCoreAssembly,
            SqlServerAssembly)
        .Build();

    protected static Assembly[] Packages =>
    [
        CoreAssembly, UnitOfWorkAssembly, IdempotencyAssembly, PostgreSqlAssembly, EntityFrameworkAssembly,
        AspNetCoreAssembly, SqlServerAssembly
    ];
}
