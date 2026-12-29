# Unit of Work & Idempotency Architecture

## 1. Purpose

This document defines the high-level architecture and design principles
for integrating Unit of Work and Idempotency into the Josephan.CQRS
ecosystem.

Its primary goals are to:

-   Ensure atomicity between business operations and idempotency
    completion.
-   Support transaction ownership and participation.
-   Keep Unit of Work independent of Idempotency.
-   Maintain provider and ORM independence.
-   Allow the same abstractions to work across HTTP requests, background
    jobs, services, and other execution contexts.

This document establishes architectural decisions, not implementation
details. Specific implementations may evolve as long as they preserve
the principles defined here.

## 2. Package Architecture

The functionality is divided into separate packages with explicit
dependency boundaries.

``` text
Josephan.CQRS
    |
    |-- Josephan.CQRS.UnitOfWork
    |       |
    |       |-- IUnitOfWork
    |       |-- IUnitOfWorkTransaction
    |       |-- IDbTransactionAccessor
    |       |-- UnitOfWorkBehavior
    |
    |-- Josephan.CQRS.Idempotency
            |
            |-- IIdempotencyStore
            |-- IdempotencyBehavior
            |
            |-- Depends on Josephan.CQRS.UnitOfWork
```

Provider-specific implementations belong in separate infrastructure
packages.

For example:

``` text
Josephan.CQRS.Idempotency.PostgreSql
    |
    |-- PostgreSqlIdempotencyStore
    |-- Npgsql integration
```

### Dependency Rules

  Package                     Allowed Dependencies
  --------------------------- ----------------------------------------------
  Josephan.CQRS               None of the above packages
  Josephan.CQRS.UnitOfWork    Josephan.CQRS
  Josephan.CQRS.Idempotency   Josephan.CQRS, Josephan.CQRS.UnitOfWork
  Provider Packages           Relevant abstractions and provider libraries

**Important architectural rules:**

1.  Unit of Work must not depend on Idempotency.
2.  Idempotency depends on Unit of Work.
3.  Unit of Work must remain independently usable without Idempotency.
4.  The core CQRS package must remain unaware of both packages.

## 3. Unit of Work Responsibilities

The Unit of Work abstraction is responsible for managing transaction
boundaries and coordinating transaction ownership.

It must support two execution scenarios.

### 3.1. Starting a New Transaction

When no transaction exists, Unit of Work starts a new transaction and
becomes its owner.

The owner is responsible for:

-   Beginning the transaction.
-   Committing the transaction.
-   Rolling back the transaction when necessary.
-   Disposing the transaction and its owned resources.

### 3.2. Participating in an Existing Transaction

When a transaction already exists, Unit of Work joins the existing
transaction without taking ownership.

In this scenario:

-   It must not begin another transaction.
-   It must not commit the existing transaction.
-   It must not roll back the existing transaction.
-   It must not dispose the existing transaction.

The original transaction owner retains full control over its lifecycle.

This allows CQRS operations to execute within transactions established
by external callers, services, jobs, or other infrastructure components.

### 3.3. Transaction Ownership

Transaction ownership must be explicit.

A participating Unit of Work scope must never accidentally commit, roll
back, or dispose a transaction owned by another component.

## 4. Core Abstractions

The following interfaces represent the proposed public contracts.

### 4.1. IUnitOfWork

Responsible for establishing a transaction scope.

``` csharp
public interface IUnitOfWork
{
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);
}
```

The implementation determines whether to create a new transaction or
participate in an existing one.

### 4.2. IUnitOfWorkTransaction

Represents the transaction scope and exposes ownership information.

``` csharp
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    bool IsOwner { get; }

    Task CommitAsync(
        CancellationToken cancellationToken = default);

    Task RollbackAsync(
        CancellationToken cancellationToken = default);
}
```

Expected behavior:

  -----------------------------------------------------------------------
  Operation               Owner Scope             Participating Scope
  ----------------------- ----------------------- -----------------------
  Commit                  Commits transaction     Does not commit

  Rollback                Rolls back transaction  Does not roll back

  Dispose                 Disposes owned          Does not dispose
                          resources               external transaction

  IsOwner                 `true`                  `false`
  -----------------------------------------------------------------------

Disposing a participating scope must not affect the underlying
transaction.

### 4.3. IDbTransactionAccessor

Provides access to the currently active ADO.NET transaction.

``` csharp
using System.Data.Common;

public interface IDbTransactionAccessor
{
    DbTransaction? CurrentTransaction { get; }
}
```

Responsibilities:

-   Expose the active transaction to infrastructure components.
-   Allow database operations to participate in the current transaction.
-   Avoid coupling the core abstractions to specific ORMs or database
    providers.

It is an accessor, not a transaction manager.

It must not expose transaction ownership or lifecycle operations.

## 5. UnitOfWorkBehavior

The UnitOfWorkBehavior coordinates transaction execution around the
downstream pipeline.

Its responsibilities are:

1.  Request a transaction scope from `IUnitOfWork`.
2.  Execute the remaining pipeline.
3.  Commit on successful execution.
4.  Roll back on failure.
5.  Dispose the acquired scope.

Conceptually:

``` text
Begin Transaction Scope
        |
        v
Execute Remaining Pipeline
        |
        +---- Success ----> Commit
        |
        +---- Failure ----> Rollback
        |
        v
Dispose Scope
```

The actual transaction lifecycle depends on ownership.

If the behavior owns the transaction, it controls its completion.

If it participates in an existing transaction, the external owner
controls its completion.

The behavior must never take ownership of an existing transaction.

## 6. Idempotency Responsibilities

The Idempotency package is responsible for preventing duplicate
execution of operations associated with the same idempotency key.

Its lifecycle consists of four primary operations:

1.  `TryClaimAsync`
2.  Execute the command handler.
3.  `CompleteAsync`
4.  `ReleaseAsync` when execution fails.

The Idempotency package depends on Unit of Work because successful
idempotency completion must participate in the business transaction.

### 6.1. Atomicity Requirement

The most important architectural requirement is:

**Business changes and idempotency completion must be committed
atomically.**

Consider the following failure scenario:

1.  A command handler executes successfully.
2.  Business changes are committed.
3.  Idempotency completion fails.
4.  The client retries the request.
5.  The command executes again.

This can produce duplicate business operations.

To prevent this, `CompleteAsync` must participate in the same
transaction as the business operation.

Consequently, either both operations commit or both operations roll
back.

## 7. Transaction Boundaries

Not all Idempotency operations should participate in the business
transaction.

Each operation has a specific transaction requirement.

  Operation         Transaction Requirement
  ----------------- -----------------------------------------
  TryClaimAsync     Independent transaction
  Command Handler   Current Unit of Work transaction
  CompleteAsync     Same transaction as the command handler
  ReleaseAsync      Independent transaction
  Final Commit      Performed by the transaction owner

### 7.1. TryClaimAsync

Claiming an idempotency key must happen independently of the business
transaction.

This ensures that the claim is visible to concurrent requests without
waiting for the business transaction to commit.

### 7.2. CompleteAsync

Completing an idempotency key must use the currently active business
transaction.

The operation must not independently commit its changes.

Its changes become permanent only when the owning Unit of Work commits.

### 7.3. ReleaseAsync

Releasing an idempotency claim must happen independently of the business
transaction.

This is particularly important when the business transaction has already
been rolled back.

The release operation must remain capable of persisting independently.

### 7.4. Independent Transaction Requirement

Provider implementations must ensure that `TryClaimAsync` and
`ReleaseAsync` execute independently of the active business transaction.

Using a separate connection is the expected approach when necessary to
guarantee this independence.

Merely executing another command while a business transaction is active
does not automatically make that command independent.

## 8. Pipeline Ordering

The required pipeline ordering is:

``` text
UnitOfWorkBehavior
        |
        v
IdempotencyBehavior
        |
        v
Command Handler
```

UnitOfWorkBehavior must wrap IdempotencyBehavior.

This ensures that the transaction is established before the idempotency
behavior executes the command handler and completes the idempotency
record.

### 8.1. Successful Execution

``` text
UnitOfWorkBehavior
    |
    |-- Begin Transaction
    |
    v
IdempotencyBehavior
    |
    |-- TryClaimAsync (Independent)
    |
    v
Command Handler
    |
    |-- Execute Business Logic
    |
    v
IdempotencyBehavior
    |
    |-- CompleteAsync (Shared Transaction)
    |
    v
UnitOfWorkBehavior
    |
    |-- Commit (Owner Only)
    |
    |-- Dispose Scope
```

### 8.2. Failed Execution

``` text
UnitOfWorkBehavior
    |
    |-- Begin Transaction
    |
    v
IdempotencyBehavior
    |
    |-- TryClaimAsync (Independent)
    |
    v
Command Handler
    |
    |-- Execution Fails
    |
    v
UnitOfWorkBehavior
    |
    |-- Rollback (Owner Only)
    |
    v
IdempotencyBehavior
    |
    |-- ReleaseAsync (Independent)
    |
    v
Rethrow Exception
```

The exact exception-handling implementation must preserve the original
failure and handle failures during rollback or release deliberately.

## 9. Provider Integration

The Unit of Work and Idempotency abstractions must remain independent of
specific database technologies.

Provider implementations are responsible for connecting the abstractions
to their underlying transaction mechanisms.

### Example: Entity Framework Core

An EF Core implementation may:

-   Use `DbContext.Database.BeginTransactionAsync` to create a
    transaction.
-   Use `DbContext.Database.CurrentTransaction` to detect an existing
    transaction.
-   Use `IDbContextTransaction.CommitAsync` and `RollbackAsync` to
    manage owned transactions.
-   Expose the underlying ADO.NET transaction through
    `GetDbTransaction()`.

Example accessor:

``` csharp
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public sealed class EfCoreDbTransactionAccessor(DbContext dbContext)
    : IDbTransactionAccessor
{
    public DbTransaction? CurrentTransaction =>
        dbContext.Database.CurrentTransaction?.GetDbTransaction();
}
```

The EF Core transaction wrapper must remain responsible for managing the
transaction lifecycle.

The underlying `DbTransaction` exposed by the accessor is borrowed and
must not be disposed by consumers.

### Provider Consistency

For `CompleteAsync` to participate in the business transaction:

-   The Idempotency Store must use the same underlying database
    connection.
-   It must execute using the active transaction.
-   It must not independently commit the shared transaction.

The provider integration must ensure that the accessor and store refer
to the same transaction context.

## 10. Design Principles

The implementation must preserve the following principles.

### Separation of Concerns

Unit of Work manages transaction lifecycle. Idempotency manages
duplicate execution prevention.

### Explicit Ownership

Only the transaction owner may commit, roll back, or dispose the
transaction.

### Transaction Participation

Infrastructure components must be able to participate in an existing
transaction without taking ownership.

### Atomicity

Business changes and idempotency completion must share the same
transaction.

### Independent Claim and Release

Claiming and releasing idempotency keys must remain independent of the
business transaction.

### Provider Independence

Core abstractions must not depend on EF Core, Dapper, Npgsql, SQL
Server, or other provider-specific libraries.

### Dependency Direction

Unit of Work must never depend on Idempotency.

## 11. Architectural Decisions Summary

  Decision                  Agreed Direction
  ------------------------- ---------------------------------------------
  Unit of Work package      Separate `Josephan.CQRS.UnitOfWork` package
  Idempotency dependency    Depends on Unit of Work
  Reverse dependency        Forbidden
  Transaction ownership     Explicit
  Existing transaction      Join without ownership
  Missing transaction       Start a new transaction
  Commit responsibility     Transaction owner only
  Rollback responsibility   Transaction owner only
  Transaction disposal      Transaction owner only
  Transaction accessor      `IDbTransactionAccessor`
  Idempotency claim         Independent transaction
  Idempotency completion    Shared business transaction
  Idempotency release       Independent transaction
  Pipeline order            UnitOfWork → Idempotency → Handler
  Provider integration      Separate infrastructure implementations

## 12. Implementation Considerations

The following details are intentionally left for the implementation
phase:

-   Exact transaction scope lifecycle and disposal behavior.
-   Behavior when nested or participating scopes encounter exceptions.
-   Handling rollback failures without losing the original exception.
-   Handling release failures without hiding the original handler
    exception.
-   Connection management and transaction propagation for each provider.
-   Dependency injection registration and service lifetimes.
-   Transaction isolation levels and provider-specific configuration.
-   Whether transaction participation should support additional
    safeguards, such as marking an existing transaction as
    rollback-only.

These implementation decisions must not violate the architectural
principles established in this document.
