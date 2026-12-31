# Multiple DbContext support

Status: implemented, targeting `1.0.0-preview.3`. The core package `Josephan.CQRS` did not change.

## Goal

An application can use several `DbContext` types, in one database or many, with one provider or several.

## Registration

One call per context. The unit of work and idempotency behaviors are added for you.

```csharp
services.AddDbContext<OrdersDbContext>(o => o.UseNpgsql(ordersConnection));
services.AddDbContext<BillingDbContext>(o => o.UseSqlServer(billingConnection));

services.AddEntityFrameworkUnitOfWork<OrdersDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Orders")
    .UsePostgresIdempotency(ordersConnection));

services.AddEntityFrameworkUnitOfWork<BillingDbContext>(u => u
    .ForCommandsInNamespace("Shop.Modules.Billing")
    .UseSqlServerIdempotency(billingConnection));
```

With one context, no selector is needed:

```csharp
services.AddEntityFrameworkUnitOfWork<AppDbContext>();
```

Without Entity Framework Core, register a keyed `IUnitOfWork` and call `AddUnitOfWork(key, ...)`.

## Global idempotency settings and fallback store

```csharp
services.AddIdempotency(i =>
{
    i.Options.Retention = TimeSpan.FromDays(7);
    i.UseInMemoryFallback(); // optional, single server only
});
```

`AddIdempotency` is optional. Its store takes the commands that have no context store. In-memory is never chosen unless you write it.

## Selectors

| Method | Matches |
| --- | --- |
| `ForCommandsInAssembly(assembly)` | commands declared in the assembly |
| `ForCommandsInNamespace(name)` | the namespace and its children, on whole segments |
| `ForCommandsAssignableTo<TMarker>()` | commands implementing the marker |

Several selectors on one context are combined with OR.

## Rules

- With one context and no selector, it takes every command.
- With several contexts, a command that matches nothing or matches twice throws.
- Every command is transactional unless marked `[NoTransaction]`.
- A `[NoTransaction]` idempotent command uses the fallback store.
- The persistence behaviors run before the application's own behaviors, so validation runs inside the transaction.

## Nested commands

- Same context: the inner command joins the transaction. If it fails, the whole unit of work rolls back.
- Different context: rejected before the inner command runs.
- There is no atomicity across contexts. Use events with an outbox.

## Startup checks

Under a host, an idempotent command without a store fails startup.

## Known limits

- With a unit of work and no idempotency registration, an idempotent command throws. Without a unit of work and without `AddIdempotency`, it runs every time.
- Nothing checks that a context's store uses the same database as the context. Using another database breaks the guarantee.
- Without a host, registration mistakes appear when the command runs.
- The provider methods on `AddIdempotency` (`UsePostgresFallback`, `UseSqlServerFallback`) need an unkeyed `IDbTransactionAccessor`, which the EF Core registration does not provide.