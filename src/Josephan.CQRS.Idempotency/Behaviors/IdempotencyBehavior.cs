using System.Diagnostics;
using Josephan.CQRS.UnitOfWork;
using System.Security.Cryptography;

namespace Josephan.CQRS.Idempotency.Behaviors;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyBehavior<TCommand, TResponse>
    : ICommandPipelineBehavior<TCommand, TResponse>
    where TCommand : IRequest<TResponse>, IIdempotentCommandBase
{
    // Resolved once per command type.
    private static readonly Lazy<string> CommandName = new(() => IdempotencyName.Of(typeof(TCommand)));

    private readonly IIdempotencyStore _store;
    private readonly IIdempotencySerializer _serializer;
    private readonly IdempotencyOptions _options;

    public IdempotencyBehavior(
        IIdempotencyStore store,
        IIdempotencySerializer serializer,
        IdempotencyOptions options)
    {
        _store = store;
        _serializer = serializer;
        _options = options;
    }

    public async Task<TResponse> Handle(
        TCommand request,
        RequestHandlerDelegate<TCommand, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request.CommandId == Guid.Empty)
            throw new ArgumentException("CommandId must not be empty.", nameof(request));

        var key = new IdempotencyKey(CommandName.Value, request.CommandId);

        var fingerprint = Convert.ToHexString(
            SHA256.HashData(_serializer.Serialize(request)));

        var claim = await _store.TryClaimAsync(
            key, fingerprint, _options.Lease, cancellationToken);

        switch (claim.Status)
        {
            case ClaimStatus.Completed:
                return _serializer.Deserialize<TResponse>(claim.Response!)!;

            case ClaimStatus.InProgress:
                throw new IdempotencyInProgressException(key);

            case ClaimStatus.Mismatch:
                throw new IdempotencyKeyMismatchException(key);
        }

        var transactional = _store is ITransactionalIdempotencyStore;
        var inUnitOfWork = UnitOfWorkHooks.IsActive;
        var succeeded = false;
        byte[]? payload = null;

        if (inUnitOfWork)
        {
            UnitOfWorkHooks.OnEnded(async committed =>
            {
                if (!committed || !succeeded)
                {
                    await _store.ReleaseAsync(key, claim.ClaimToken, CancellationToken.None);
                }
                else if (!transactional)
                {
                    await CompleteAsync(key, claim.ClaimToken, payload!);
                }
            });
        }

        TResponse response;

        try
        {
            response = await next(request, cancellationToken);
        }
        catch (Exception exception)
        {
            // Inside a unit of work the key is released after the rollback.
            if (!inUnitOfWork)
            {
                try
                {
                    await _store.ReleaseAsync(key, claim.ClaimToken, CancellationToken.None);
                }
                catch (Exception releaseException)
                {
                    // Keep the original failure. The lease frees the key later.
                    exception.Data["ReleaseException"] = releaseException;
                }
            }

            throw;
        }

        payload = _serializer.Serialize(response);

        if (transactional || !inUnitOfWork)
        {
            var completed = await CompleteAsync(key, claim.ClaimToken, payload);

            if (!completed && transactional)
                throw new IdempotencyClaimLostException(key);
        }

        succeeded = true;

        return response;
    }

    private ValueTask<bool> CompleteAsync(IdempotencyKey key, Guid claimToken, byte[] payload)
        => _store.CompleteAsync(key, claimToken, payload, _options.Retention, CancellationToken.None);
}
