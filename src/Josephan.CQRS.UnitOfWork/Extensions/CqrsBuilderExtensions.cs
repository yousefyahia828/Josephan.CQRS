using System.Diagnostics;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Extension methods for adding Unit of Work behaviors to the CQRS pipeline.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class CqrsBuilderExtensions
{
    /// <summary>
    /// Adds the Unit of Work pipeline behavior for commands.
    /// </summary>
    /// <remarks>
    /// The behavior manages the transaction scope around command execution.
    /// When combined with other command behaviors, registration order determines
    /// the execution order.
    /// </remarks>
    /// <param name="builder">The CQRS builder.</param>
    /// <returns>The same builder.</returns>
    public static CqrsBuilder AddUnitOfWorkBehavior(this CqrsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddCommandBehavior(typeof(UnitOfWorkBehavior<,>));
    }
}