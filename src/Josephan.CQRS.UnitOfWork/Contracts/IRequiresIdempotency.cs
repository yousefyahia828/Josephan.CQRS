using System.ComponentModel;

namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// A command that must not run unless idempotency is set up. Implemented by Josephan.CQRS.Idempotency.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IRequiresIdempotency;
