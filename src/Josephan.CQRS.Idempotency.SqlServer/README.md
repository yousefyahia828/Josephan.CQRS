# Josephan.CQRS.Idempotency.SqlServer

> SQL Server store for [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency). A key is completed **inside your business transaction**, so both commit or neither does.

```bash
dotnet add package Josephan.CQRS.Idempotency.SqlServer --prerelease
```

## Setup with EF Core

```bash
dotnet add package Josephan.CQRS.UnitOfWork.EntityFrameworkCore --prerelease
```

```csharp
services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
services.AddEntityFrameworkUnitOfWork<AppDbContext>();

services.AddIdempotency(b => b.UseSqlServer(connectionString));

services.AddCQRS(options =>
{
    options.AddHandlersFromAssemblies(typeof(Program).Assembly);
    options.AddUnitOfWorkBehavior();      // must come first
    options.AddIdempotencyBehavior();
});
```

Use the same database as your business data. Without EF Core, register your own `IDbTransactionAccessor` and `IUnitOfWork`.

## Options

```csharp
services.AddIdempotency(b => b.UseSqlServer(connectionString, o =>
{
    o.Schema = "cqrs";                                  // default
    o.TableName = "IdempotencyKeys";
    o.SchemaProvisioning = SchemaProvisioning.Auto;     // or None
    o.CleanupBatchSize = 1000;
}));
```

## Creating the table yourself

With `SchemaProvisioning.Auto` (the default) the schema and table are created at startup. If your application may not run DDL, set `SchemaProvisioning.None` and run this once:

```sql
IF SCHEMA_ID(N'cqrs') IS NULL EXEC(N'CREATE SCHEMA [cqrs]');

IF OBJECT_ID(N'[cqrs].[IdempotencyKeys]', N'U') IS NULL
BEGIN
    CREATE TABLE [cqrs].[IdempotencyKeys] (
        CommandType nvarchar(400) COLLATE Latin1_General_BIN2 NOT NULL,
        CommandId uniqueidentifier NOT NULL,
        Fingerprint nvarchar(256) NOT NULL,
        Status smallint NOT NULL,
        ClaimToken uniqueidentifier NOT NULL,
        Response varbinary(max) NULL,
        ExpiresAt datetimeoffset(7) NOT NULL,
        CONSTRAINT [PK_IdempotencyKeys] PRIMARY KEY (CommandId, CommandType));

    CREATE INDEX [IX_IdempotencyKeys_ExpiresAt] ON [cqrs].[IdempotencyKeys] (ExpiresAt);
END
```

For other names, generate the script with `SqlServerIdempotencyScripts.GetCreateTableScript(schema, tableName)`.

## Limitations

- Command type names can be at most **400 characters**.
- Command types that differ only in case are different keys.

## Related packages

- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)
- [`Josephan.CQRS.UnitOfWork.EntityFrameworkCore`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork.EntityFrameworkCore)
- [`Josephan.CQRS.Idempotency.AspNetCore`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.AspNetCore)
- [`Josephan.CQRS.Idempotency.PostgreSql`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.PostgreSql)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
