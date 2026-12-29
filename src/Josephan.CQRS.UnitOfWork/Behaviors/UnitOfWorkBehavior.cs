using System.Diagnostics;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Runs a command inside a unit of work: commits when it succeeds and rolls back when it throws.
/// </summary>
/// <typeparam name="TRequest">The command type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public sealed class UnitOfWorkBehavior<TRequest, TResponse>
    : ICommandPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the behavior.</summary>
    /// <param name="unitOfWork">The unit of work.</param>
    public UnitOfWorkBehavior(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (typeof(TRequest).IsDefined(typeof(NoTransactionAttribute), inherit: false))
        {
            return await next(request, cancellationToken);
        }

        var transaction =
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

        if (!transaction.IsOwner)
        {
            await using (transaction)
            {
                try
                {
                    return await next(request, cancellationToken);
                }
                catch (Exception exception)
                {
                    // The owner must not commit, even if a caller swallows this exception.
                    UnitOfWorkHooks.MarkRollbackOnly(exception);
                    throw;
                }
            }
        }

        var hooks = UnitOfWorkHooks.Start();
        var committed = false;

        try
        {
            await using (transaction)
            {
                try
                {
                    var response = await next(request, cancellationToken);

                    if (hooks.Failure is { } failure)
                    {
                        throw new UnitOfWorkRollbackOnlyException(failure);
                    }

                    await transaction.CommitAsync(cancellationToken);
                    committed = true;

                    return response;
                }
                catch (Exception exception)
                {
                    try
                    {
                        await transaction.RollbackAsync(CancellationToken.None);
                    }
                    catch (Exception rollbackException)
                    {
                        // Keep the original failure.
                        exception.Data["RollbackException"] = rollbackException;
                    }

                    throw;
                }
            }
        }
        finally
        {
            // Runs after the transaction is disposed, so its locks are released.
            await hooks.EndAsync(committed);
        }
    }
}
