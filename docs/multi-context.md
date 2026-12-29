# Multiple DbContext support

Status: accepted for implementation, targeting `1.0.0-preview.3`. The core package `Josephan.CQRS` does not change. API names are provisional.

## Goal

An application can use several `DbContext` types, in one database or many, with one provider or several. Single-context applications keep working without changes.

## Registration

One call per context, next to `AddCQRS`:

```csharp
services.AddCqrsPersistence<OrdersDbContext>(p => p
    .ForCommandsInNamespace("Shop.Modules.Orders")
    .UsePostgresIdempotency(ordersDataSource));
```

## Packages

| Package | Adds |
| --- | --- |
| `UnitOfWork` | `PersistenceBuilder` (service collection and context key only), selectors, command map |
| `UnitOfWork.EntityFrameworkCore` | `AddCqrsPersistence<TContext>` |
| `Idempotency.PostgreSql` / `SqlServer` | `UsePostgresIdempotency` / `UseSqlServerIdempotency` on the builder |

No new package and no new package dependency.

## Selectors

| Method | Matches |
| --- | --- |
| `ForCommandsInAssembly(assembly)` | commands declared in the assembly |
| `ForCommandsInNamespace(name)` | the namespace and its children, on whole segments |
| `ForCommandsAssignableTo<TMarker>()` | commands implementing the marker |

Several selectors on one context are combined with OR. There is no public custom predicate for now.

## Resolving the context

- Each context registers `IUnitOfWork` as a keyed service. The key is `typeof(TContext)`.
- The command map applies the selectors the first time a command type is seen and caches the key. It does not depend on host startup, so console applications behave the same.
- With one context and no selector, it takes every command.
- With several contexts, or once a selector is used, a command that matches nothing or matches twice throws. It never falls back to another context.
- Under a host, startup checks every command that has a registered handler and lists the mapping in the log.
- Without `AddCqrsPersistence`, the behavior resolves the unkeyed `IUnitOfWork`, as today.

## Transactions

- Every command is transactional unless marked `[NoTransaction]`.
- An idempotent command cannot be `[NoTransaction]`, and its context needs a store.

## Pipeline order

The persistence behaviors are inserted before all other pipeline behaviors: unit of work, then idempotency. Call order does not matter and repeated calls add nothing twice. The application's own behaviors, including validation and logging, run inside the transaction.

## Nested commands

- Same context: the inner command joins. A failure marks that context's transaction rollback-only.
- Different context: rejected before the inner command runs, also from a new DI scope.
- A `[NoTransaction]` command does not clear the current context.

There is no atomicity across contexts. Use events with an outbox.

## Idempotency

- Store, transaction accessor and cleanup are registered per context key.
- The key is written in the command's transaction, so the store must use the context's database.
- Lease and retention have global defaults.

## Compatibility

The current registration methods keep working for one context until at least `1.0.0`. Mixing them with `AddCqrsPersistence` fails startup.

## Implementation order

1. `UnitOfWork`: builder, selectors, command map, keyed resolution, nested command rules.
2. `UnitOfWork.EntityFrameworkCore`: `AddCqrsPersistence<TContext>`.
3. `Idempotency`: per-context store, then PostgreSQL and SQL Server.
4. Startup checks, mapping log, READMEs and a modular monolith sample.

Each step is its own pull request and keeps single-context applications working.

## Open question

Can startup reliably check that a store and its context use the same database?