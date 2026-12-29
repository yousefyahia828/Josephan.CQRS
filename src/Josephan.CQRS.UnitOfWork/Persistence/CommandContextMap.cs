using System.Collections.Concurrent;

namespace Josephan.CQRS.UnitOfWork;

// Filled during registration, read when commands run.
internal sealed class CommandContextMap
{
    private readonly Dictionary<object, List<Func<Type, bool>>> _contexts = [];
    private readonly ConcurrentDictionary<Type, object> _resolved = new();

    public void AddContext(object key) => _contexts.TryAdd(key, []);

    public void AddSelector(object key, Func<Type, bool> selector) => _contexts[key].Add(selector);

    // Failures are not cached, so every attempt reports the same error.
    public object Find(Type command) => _resolved.GetOrAdd(command, Resolve);

    private object Resolve(Type command)
    {
        if (_contexts.Count == 1 && _contexts.Values.First().Count == 0)
        {
            return _contexts.Keys.First();
        }

        var matches = _contexts
            .Where(context => context.Value.Any(selector => selector(command)))
            .Select(context => context.Key)
            .ToList();

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new InvalidOperationException(
                $"No unit of work context takes {command.FullName}. " +
                "Add a ForCommands... selector to one context, or mark the command with [NoTransaction]."),
            _ => throw new InvalidOperationException(
                $"{command.FullName} matches several unit of work contexts: {string.Join(", ", matches)}.")
        };
    }
}
