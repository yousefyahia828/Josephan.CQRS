using System.Diagnostics;
using Josephan.CQRS.Idempotency.Behaviors;

namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Extension methods for adding idempotency to the CQRS pipeline.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class CqrsBuilderExtensions
{
    /// <summary>
    /// Adds the idempotency pipeline behavior for commands that implement
    /// <see cref="IIdempotentCommand"/> or <see cref="IIdempotentCommand{TResponse}"/>.
    /// </summary>
    /// <remarks>
    /// Behaviors run in registration order, so call this after validation and after
    /// <c>AddUnitOfWorkBehavior()</c>: the unit of work must wrap idempotency.
    /// Without it, idempotent commands are executed every time.
    /// </remarks>
    /// <param name="builder">The CQRS builder.</param>
    /// <returns>The same builder.</returns>
    public static CqrsBuilder AddIdempotencyBehavior(this CqrsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddCommandBehavior(typeof(IdempotencyBehavior<,>));
    }
}
