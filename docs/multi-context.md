# Multiple DbContext support

Status: draft, targeting `1.0.0-preview.3`. The core package `Josephan.CQRS` does not change. All API names are provisional.

## Goal

An application can use several `DbContext` types, in one database or many, with one provider or several. Single-context applications keep working without changes.

## Registration

One call per context, next to `AddCQRS`:

```csharp
services.AddCqrsPersistence<OrdersDbContext>(p => p
    .ForCommandsInNamespace("Shop.Modules.Orders")
    .UsePostgresIdempotency(ordersDataSource));
```

Selectors: `ForCommandsInAssembly`, `ForCommandsInNamespace` (includes child namespaces, matches whole segments) and `ForCommandsAssignableTo<TMarker>`.

## Rules

1. Each transactional command belongs to exactly one context.
2. With one context and no selector, it takes every command.
3. With several contexts, or once a selector is used, a command that matches nothing or matches twice fails startup.
4. Every command is transactional unless marked `[NoTransaction]`.
5. An idempotent command cannot be `[NoTransaction]`, and its context needs a store. Both fail startup.
6. Startup logs which context each command uses.

## Pipeline order

The persistence behaviors are inserted before all other pipeline behaviors: unit of work first, then idempotency. The call order of `AddCQRS` and `AddCqrsPersistence` does not matter, and repeated calls add nothing twice.

Consequence: the application's own behaviors, including validation and logging, run inside the transaction.

## Nested commands

- Same context: the inner command joins the transaction. A failure marks it rollback-only.
- Different context: rejected before the inner command runs, also when it is sent from a new DI scope.
- A `[NoTransaction]` command does not clear the current context, so it cannot be used to get around the rule.

There is no atomicity across contexts. Use events with an outbox.

## Idempotency

- Each context has its own store, table and cleanup. The key is written in the command's transaction.
- Lease and retention have global defaults.
- The store must use the same database as its context.

## Compatibility

`AddEntityFrameworkUnitOfWork`, `AddIdempotency` and the behavior methods keep working for one context until at least `1.0.0`. Mixing them with `AddCqrsPersistence` fails startup.

## Verified by spike

Behavior order from outside the core, and isolation between two PostgreSQL databases with the real `UnitOfWorkBehavior`. The spike used a stand-in router and unit of work.

## Open questions

- Can startup reliably check that a store and its context use the same database?
- What changes in `IUnitOfWork` for custom implementations?
- Where does `AddCqrsPersistence` live, so that unit of work does not depend on idempotency?
