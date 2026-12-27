using System.Diagnostics;
using System.Collections.Concurrent;

namespace Josephan.CQRS.Idempotency.InMemory;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class InMemoryIdempotencyStore : IIdempotencyStore, IExpiredKeyRemover
{
    private readonly ConcurrentDictionary<IdempotencyKey, InMemoryEntry> _entries = new();
    private readonly TimeProvider _timeProvider;

    public InMemoryIdempotencyStore(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public ValueTask<ClaimResult> TryClaimAsync(
        IdempotencyKey key,
        string fingerprint,
        TimeSpan lease,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = _timeProvider.GetUtcNow();

            var entry = new InMemoryEntry(
                ClaimStatus.InProgress,
                Guid.NewGuid(),
                fingerprint,
                now.Add(lease));

            if (_entries.TryAdd(key, entry))
            {
                return ValueTask.FromResult(
                    new ClaimResult(ClaimStatus.Claimed, entry.ClaimToken));
            }

            if (!_entries.TryGetValue(key, out var existingEntry))
            {
                continue;
            }

            if (existingEntry.ExpiresAt <= now)
            {
                if (_entries.TryUpdate(key, entry, existingEntry))
                {
                    return ValueTask.FromResult(
                        new ClaimResult(ClaimStatus.Claimed, entry.ClaimToken));
                }

                continue;
            }

            if (!string.Equals(fingerprint, existingEntry.Fingerprint, StringComparison.Ordinal))
            {
                return ValueTask.FromResult(
                    new ClaimResult(ClaimStatus.Mismatch));
            }

            // InProgress or Completed
            return ValueTask.FromResult(
                new ClaimResult(existingEntry.Status, Response: existingEntry.Response));
        }
    }

    public ValueTask<bool> CompleteAsync(
        IdempotencyKey key,
        Guid claimToken,
        byte[] response,
        TimeSpan retention,
        CancellationToken cancellationToken)
    {
        if (!_entries.TryGetValue(key, out var existingEntry) ||
            existingEntry.ClaimToken != claimToken ||
            existingEntry.Status != ClaimStatus.InProgress)
        {
            return ValueTask.FromResult(false);
        }

        var newEntry = existingEntry with
        {
            Status = ClaimStatus.Completed,
            Response = response,
            ExpiresAt = _timeProvider.GetUtcNow().Add(retention)
        };

        return ValueTask.FromResult(_entries.TryUpdate(key, newEntry, existingEntry));
    }

    public ValueTask ReleaseAsync(
        IdempotencyKey key,
        Guid claimToken,
        CancellationToken cancellationToken)
    {
        if (!_entries.TryGetValue(key, out var existingEntry) ||
            existingEntry.ClaimToken != claimToken ||
            existingEntry.Status != ClaimStatus.InProgress)
        {
            return ValueTask.CompletedTask;
        }

        _entries.TryRemove(KeyValuePair.Create(key, existingEntry));

        return ValueTask.CompletedTask;
    }

    public ValueTask<int> RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var removed = 0;

        foreach (var pair in _entries)
        {
            if (pair.Value.ExpiresAt <= now && _entries.TryRemove(pair))
            {
                removed++;
            }
        }

        return ValueTask.FromResult(removed);
    }
}
