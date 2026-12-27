# Josephan.CQRS.UnitOfWork.EntityFrameworkCore

> Entity Framework Core implementation of [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork). Works with any relational EF Core provider.

```bash
dotnet add package Josephan.CQRS.UnitOfWork.EntityFrameworkCore --prerelease
```

## Setup

```csharp
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString)); // or UseSqlServer
services.AddEntityFrameworkUnitOfWork<AppDbContext>();

services.AddCQRS(options =>
{
    options.AddHandlersFromAssemblies(typeof(Program).Assembly);
    options.AddUnitOfWorkBehavior();
});
```

## How it behaves

- The owner of the transaction calls `SaveChangesAsync` before it commits, so a handler does not have to.
- On rollback the change tracker is cleared.
- If a transaction already exists, the command joins it. **The code that owns it must call `SaveChangesAsync` and commit.**

## Limitations

- **One `DbContext` per application.** Registering a second one throws at startup.
- **Retrying execution strategies are not supported** (`EnableRetryOnFailure`).
- `TransactionScope` is not supported.

## Related packages

- [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork)
- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)
- [`Josephan.CQRS.Idempotency.PostgreSql`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.PostgreSql)
- [`Josephan.CQRS.Idempotency.SqlServer`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.SqlServer)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
