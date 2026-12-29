# Josephan.CQRS.UnitOfWork

> Runs every command of [`Josephan.CQRS`](https://www.nuget.org/packages/Josephan.CQRS) inside a database transaction: commit on success, rollback on exception.

```bash
dotnet add package Josephan.CQRS.UnitOfWork --prerelease
```

## Setup

```csharp
services.AddCQRS(options =>
{
    options.AddHandlersFromAssemblies(typeof(Program).Assembly);
    options.AddUnitOfWorkBehavior();   // register before AddIdempotencyBehavior()
});
```

You also need an `IUnitOfWork` implementation. Use the Entity Framework Core package, or write your own:

```csharp
public interface IUnitOfWork
{
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
```

`BeginTransactionAsync` must join an existing transaction when there is one and return `IsOwner = false`. Only the owner commits or rolls back.

## How it behaves

- Applies to commands only. Queries never open a transaction.
- A command sent from inside another command joins the same transaction.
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
