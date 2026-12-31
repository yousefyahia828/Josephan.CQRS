using System.ComponentModel;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// The unit of work contexts of the application, for packages that build on the unit of work.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IUnitOfWorkContexts
{
    /// <summary>The key of the context whose command is running, or <c>null</c>.</summary>
    object? CurrentKey { get; }

    /// <summary>Returns the key of the context that takes the command.</summary>
    /// <param name="command">The command type.</param>
    /// <returns>The context key.</returns>
    /// <exception cref="InvalidOperationException">No context takes the command, or several do.</exception>
    object FindKey(Type command);
}
