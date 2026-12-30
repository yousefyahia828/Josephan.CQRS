# Josephan.CQRS.UnitOfWork

> Runs every command of [`Josephan.CQRS`](https://www.nuget.org/packages/Josephan.CQRS) inside a database transaction: commit on success, rollback on exception.

```bash
dotnet add package Josephan.CQRS.UnitOfWork --prerelease
```

## Setup

With EF Core, use [`Josephan.CQRS.UnitOfWork.EntityFrameworkCore`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork.EntityFrameworkCore). Otherwise implement `IUnitOfWork`, register it as a keyed service and add it with the same key:

```csharp
services.AddKeyedScoped<IUnitOfWork, MyUnitOfWork>("main");
services.AddUnitOfWork("main");
```

`AddUnitOfWork` adds the pipeline behavior. It runs before your own behaviors, so validation and logging run inside the transaction.

## Several contexts

Register one per context and say which commands each takes:

| Method | Takes |
|---|---|
| `ForCommandsInAssembly(assembly)` | commands declared in the assembly |
| `ForCommandsInNamespace(name)` | the namespace and its child namespaces |
| `ForCommandsAssignableTo<TMarker>()` | commands implementing the marker |

With one context and no selector, it takes every command. With several, a command that matches none or two of them throws.

Mark a command with `[NoTransaction]` to run it without a unit of work of its own.

## Implementing `IUnitOfWork`

```csharp
public interface IUnitOfWork
{
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
```

`BeginTransactionAsync` must join an existing transaction when there is one and return `IsOwner = false`. Only the owner commits or rolls back.

## How it behaves

- Applies to commands only. Queries never open a transaction.
- A command sent from inside another command of the same context joins its transaction.
- A command cannot call a command of another context. There is no atomicity across contexts.
- Any exception rolls back. A handler that *returns* a failure result is committed.
- A failed nested command makes the whole unit of work rollback-only. If the outer handler catches its exception, the owner still rolls back and throws `UnitOfWorkRollbackOnlyException`.
- When code outside the behavior owns the transaction, rolling back after a failure is that code's job.

## End-of-transaction callbacks

Run code once you know whether the commit succeeded:

```csharp
if (UnitOfWorkHooks.IsActive)
{
    UnitOfWorkHooks.OnEnded(committed =>
    {
        // runs after commit or rollback
        return Task.CompletedTask;
    });
}
```

Callbacks are not durable (they are lost if the process stops), and their exceptions are traced and ignored. When code outside the behavior owns the transaction, `IsActive` is `false`. Use an outbox for work that must not be lost.

## Related packages

- [`Josephan.CQRS`](https://www.nuget.org/packages/Josephan.CQRS)
- [`Josephan.CQRS.UnitOfWork.EntityFrameworkCore`](https://www.nuget.org/packages/Josephan.CQRS.UnitOfWork.EntityFrameworkCore)
- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
