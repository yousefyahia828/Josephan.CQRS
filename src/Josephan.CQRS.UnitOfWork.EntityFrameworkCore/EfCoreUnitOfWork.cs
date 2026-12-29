using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data.Common;
using System.Diagnostics;

namespace Josephan.CQRS.UnitOfWork.EntityFrameworkCore;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class EfCoreUnitOfWork<TContext>(TContext context) : IUnitOfWork, IDbTransactionAccessor
    where TContext : DbContext
{
    public DbTransaction? CurrentTransaction
        => context.Database.CurrentTransaction?.GetDbTransaction();

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            return new ParticipatingTransaction();
        }

        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        return new OwnedTransaction(context, transaction);
    }

    private sealed class OwnedTransaction(DbContext context, IDbContextTransaction transaction)
        : IUnitOfWorkTransaction
    {
        public bool IsOwner => true;

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            // Saves whatever the handler did not save, so it is committed with the rest.
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            // The tracked entities no longer match the database.
            context.ChangeTracker.Clear();
            await transaction.RollbackAsync(cancellationToken);
        }

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }

    private sealed class ParticipatingTransaction : IUnitOfWorkTransaction
    {
        public bool IsOwner => false;

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
