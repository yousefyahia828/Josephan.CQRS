# Josephan.CQRS.Idempotency.PostgreSql

> PostgreSQL store for [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency). A key is completed **inside your business transaction**, so both commit or neither does.

```bash
dotnet add package Josephan.CQRS.Idempotency.PostgreSql --prerelease
```

## Setup with EF Core

```bash
dotnet add package Josephan.CQRS.UnitOfWork.EntityFrameworkCore --prerelease
```

```csharp
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
services.AddEntityFrameworkUnitOfWork<AppDbContext>();

services.AddIdempotency(b => b.UsePostgres(connectionString));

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
services.AddIdempotency(b => b.UsePostgres(connectionString, o =>
{
    o.Schema = "cqrs";                                  // default
    o.TableName = "idempotency_keys";
    o.SchemaProvisioning = SchemaProvisioning.Auto;     // or None
    o.CleanupBatchSize = 1000;
}));
```

## Creating the table yourself

With `SchemaProvisioning.Auto` (the default) the schema and table are created at startup. If your application may not run DDL, set `SchemaProvisioning.None` and run this once:

```sql
CREATE SCHEMA IF NOT EXISTS "cqrs";

CREATE TABLE IF NOT EXISTS "cqrs"."idempotency_keys" (
    command_type text NOT NULL,
    command_id uuid NOT NULL,
    fingerprint text NOT NULL,
    status smallint NOT NULL,
    claim_token uuid NOT NULL,
    response bytea NULL,
    expires_at timestamptz NOT NULL,
    CONSTRAINT "pk_idempotency_keys" PRIMARY KEY (command_id, command_type)
);

CREATE INDEX IF NOT EXISTS "ix_idempotency_keys_expires_at"
    ON "cqrs"."idempotency_keys" (expires_at);
```

For other names, generate the script with `PostgreSqlIdempotencyScripts.GetCreateTableScript(schema, tableName)`.

## Limitations

- Command type names can be at most **512 characters**.
- You can also pass an `NpgsqlDataSource` factory: `UsePostgres(sp => dataSource)`.

## Related packages

- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)
- [`Josephan.CQRS.UnitOfWork.EntityFrameworkCore`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork.EntityFrameworkCore)
- [`Josephan.CQRS.Idempotency.AspNetCore`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.AspNetCore)
- [`Josephan.CQRS.Idempotency.SqlServer`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.SqlServer)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
