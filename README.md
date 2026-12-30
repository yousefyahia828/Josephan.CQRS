# Josephan.CQRS

> A lightweight, low-allocation CQRS library for .NET, with optional packages for transactions and idempotent commands.

## Packages

| Package | What it gives you | Depends on |
|---|---|---|
| [Josephan.CQRS](src/Josephan.CQRS/README.md) | Commands, queries, notifications, pipeline behaviors | — |
| [Josephan.CQRS.UnitOfWork](src/Josephan.CQRS.UnitOfWork/README.md) | A transaction around every command | core |
| [Josephan.CQRS.UnitOfWork.EntityFrameworkCore](src/Josephan.CQRS.UnitOfWork.EntityFrameworkCore/README.md) | The unit of work on EF Core | UnitOfWork |
| [Josephan.CQRS.Idempotency](src/Josephan.CQRS.Idempotency/README.md) | Run a command once, replay its response | UnitOfWork |
| [Josephan.CQRS.Idempotency.PostgreSql](src/Josephan.CQRS.Idempotency.PostgreSql/README.md) | PostgreSQL store | Idempotency |
| [Josephan.CQRS.Idempotency.SqlServer](src/Josephan.CQRS.Idempotency.SqlServer/README.md) | SQL Server store | Idempotency |
| [Josephan.CQRS.Idempotency.AspNetCore](src/Josephan.CQRS.Idempotency.AspNetCore/README.md) | Exceptions to problem details | Idempotency |

The core targets .NET 8 and runs on later versions. Everything except the core is in **preview**.

## Quick start

```bash
dotnet add package Josephan.CQRS
```

```csharp
services.AddCQRS(o => o.AddHandlersFromAssemblies(typeof(Program).Assembly));

public sealed record Ping(string Text) : IQuery<string>;

public sealed class PingHandler : IQueryHandler<Ping, string>
{
    public Task<string> Handle(Ping query, CancellationToken ct) => Task.FromResult(query.Text);
}
```

## Transactions and idempotency together

```csharp
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
services.AddEntityFrameworkUnitOfWork<AppDbContext>(u => u
    .UsePostgresIdempotency(connectionString));   // or UseSqlServerIdempotency
services.AddIdempotencyExceptionHandler();

services.AddCQRS(o => o.AddHandlersFromAssemblies(typeof(Program).Assembly));
```

The transaction and idempotency behaviors are added for you, in the right order.

## Several DbContexts

One call per context, and each command belongs to exactly one:

```csharp
services.AddEntityFrameworkUnitOfWork<OrdersDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Orders")
    .UsePostgresIdempotency(ordersConnection));

services.AddEntityFrameworkUnitOfWork<BillingDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Billing")
    .UseSqlServerIdempotency(billingConnection));
```

See [Multiple DbContext support](docs/multi-context.md).

## Not supported yet

- One transaction across several contexts or databases. A command cannot call another context.
- EF Core retrying execution strategies (`EnableRetryOnFailure`).
- An outbox: calls to external systems are not made exactly once.
- Unit of work without EF Core needs your own implementation.
- Idempotency stores other than PostgreSQL, SQL Server and in-memory need a custom `IIdempotencyStore`.

## Working on the repository

```bash
dotnet test                                                   # Docker is needed for the database tests
docker compose --profile sample up -d --build                 # sample API on http://localhost:5080
docker compose run --rm k6 run /scripts/cqrs-test.js          # load test
```

- Sample scenarios: `samples/Josephan.CQRS.Sample.Api/scenarios.ps1`.
- Use your own servers for tests with `IDEMPOTENCY_TEST_POSTGRES` or `IDEMPOTENCY_TEST_SQLSERVER`.
- `scripts/test-packages.ps1` packs everything and installs it into a new app.
- Libraries are built without symbols. To debug them: `dotnet build -p:DebugLibraries=true`.

## License

[MIT](LICENSE.txt) © [Yousef Yahia](https://github.com/yousefyahia828)
