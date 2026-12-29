namespace Josephan.CQRS.UnitOfWork.EntityFrameworkCore;

// One per registered DbContext.
internal sealed class EntityFrameworkContext(Type type)
{
    public Type Type { get; } = type;
}
