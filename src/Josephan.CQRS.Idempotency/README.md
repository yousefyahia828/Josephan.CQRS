# Josephan.CQRS.Idempotency

> Makes commands of [`Josephan.CQRS`](https://www.nuget.org/packages/Josephan.CQRS) safe to retry: the same command ID runs once, and later calls get the stored response.

```bash
dotnet add package Josephan.CQRS.Idempotency --prerelease
```

## Setup

With a database, give each context its store:

```csharp
services.AddEntityFrameworkUnitOfWork<AppDbContext>(u => u
    .UsePostgresIdempotency(connectionString));   // or UseSqlServerIdempotency
```

For commands without a database context, choose a fallback store:

```csharp
services.AddIdempotency(b => b.UseInMemoryFallback());    // one server only
```

No store is chosen for you. The pipeline behavior is added by either call.

```csharp
public sealed record CreateOrderCommand(Guid CommandId, string Product)
    : IIdempotentCommand<Guid>;
```

The `CommandId` comes from the caller (for example an `Idempotency-Key` header) and must be the same on every retry.

## Renaming commands

The key is the command name and the `CommandId`. The name is the full type name unless you set one:

```csharp
[IdempotencyName("orders.create")]
public sealed record CreateOrderCommand(Guid CommandId, string Product)
    : IIdempotentCommand<Guid>;
```

**Best practice:** give every idempotent command an `[IdempotencyName]` from the start. Pick a short name such as `orders.create` and do not change it after release.

- Before renaming or moving a command that is already in use, set the name to its **old** full type name. A new name means new keys, so a retry would run again.
- Names must be unique and at most 400 characters.
- Renaming a property changes the payload, so a retry of an earlier command gets `IdempotencyKeyMismatchException`.

## What a caller gets

| Situation | Result |
|---|---|
| First call | The handler runs; a successful response is stored |
| Retry after success | The stored response, without running the handler |
| Same ID while still running | `IdempotencyInProgressException` |
| Same ID, different payload | `IdempotencyKeyMismatchException` |
| The handler threw | The key is released; a retry runs again |
| The claim was lost before completion (database stores) | `IdempotencyClaimLostException`, and the transaction rolls back |

## Options

One call sets them for every store:

```csharp
services.AddIdempotency(b =>
{
    b.Options.Lease = TimeSpan.FromMinutes(1);          // how long a running command holds its key
    b.Options.Retention = TimeSpan.FromHours(24);       // how long a response is replayed
    b.Options.CleanupInterval = TimeSpan.FromMinutes(5);
});
```

Set `Lease` longer than your slowest command.

## Things to know

- Each context has its own store. A command whose context has none uses the fallback store.
- A `[NoTransaction]` command uses the fallback store.
- The host fails to start when an idempotent command has no store.
- With a unit of work and no idempotency registration, an idempotent command throws. Without a unit of work and without `AddIdempotency`, it runs every time.- The store of a context must use the same database as the context. This is not checked.
- The key is the command name and `CommandId`. In a multi-tenant system, put the tenant in the command or make sure IDs are unique across tenants.
- Responses are serialized with `System.Text.Json` by default; replace it with `UseSerializer`.
- Returned failure results are successful executions, so they are stored and replayed.
- **The guarantee covers your database transaction only.** External calls (payments, email) can repeat; give them their own idempotency key or use an outbox.
- With a transaction you own yourself and roll back, the key stays claimed until the lease expires.
- The in-memory store is per process and not atomic with your database.
- A custom store that completes inside the business transaction must implement `ITransactionalIdempotencyStore`.

## Related packages

- [`Josephan.CQRS.Idempotency.PostgreSql`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.PostgreSql)
- [`Josephan.CQRS.Idempotency.SqlServer`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.SqlServer)
- [`Josephan.CQRS.Idempotency.AspNetCore`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.AspNetCore)
- [`Josephan.CQRS.UnitOfWork`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
