using System.Collections.Concurrent;

namespace Josephan.CQRS.UnitTests.Support;

/// <summary>What happened in one test. Each provider has its own, so tests can run in parallel.</summary>
public sealed class Recorder
{
    private readonly ConcurrentQueue<string> _events = new();

    public string[] Events => [.. _events];

    public CancellationToken Token { get; set; }

    public void Add(string name) => _events.Enqueue(name);
}
