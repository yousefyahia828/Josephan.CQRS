namespace Josephan.CQRS.UnitOfWork;

internal sealed class UnitOfWorkContexts(CommandContextMap map) : IUnitOfWorkContexts
{
    public object? CurrentKey => CurrentContext.Key;

    public object FindKey(Type command) => map.Find(command);
}
