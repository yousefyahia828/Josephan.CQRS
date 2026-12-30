# Josephan.CQRS.UnitOfWork.EntityFrameworkCore

> Entity Framework Core implementation of [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork). Works with any relational EF Core provider.

```bash
dotnet add package Josephan.CQRS.UnitOfWork.EntityFrameworkCore --prerelease
```

## Setup

```csharp
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString)); // or UseSqlServer
services.AddEntityFrameworkUnitOfWork<AppDbContext>();

services.AddCQRS(o => o.AddHandlersFromAssemblies(typeof(Program).Assembly));
```

Every command now runs in a transaction. Mark one with `[NoTransaction]` to opt out.

## Several DbContexts

```csharp
services.AddEntityFrameworkUnitOfWork<OrdersDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Orders"));

services.AddEntityFrameworkUnitOfWork<BillingDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Billing"));
```

The selectors are described in the [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork) package.

## How it behaves

- The owner of the transaction calls `SaveChangesAsync` before it commits, so a handler does not have to.
- On rollback the change tracker is cleared.
- If a transaction already exists, the command joins it. **The code that owns it must call `SaveChangesAsync` and commit.**

## Limitations

- A command cannot call a command of another context.
- **Retrying execution strategies are not supported** (`EnableRetryOnFailure`).
- `TransactionScope` is not supported.

## Related packages

- [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork)
- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)
- [`Josephan.CQRS.Idempotency.PostgreSql`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.PostgreSql)
- [`Josephan.CQRS.Idempotency.SqlServer`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.SqlServer)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
