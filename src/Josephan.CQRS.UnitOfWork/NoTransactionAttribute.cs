namespace Josephan.CQRS.UnitOfWork;

/// <summary>
/// Runs a command without a unit of work of its own.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class NoTransactionAttribute : Attribute;
