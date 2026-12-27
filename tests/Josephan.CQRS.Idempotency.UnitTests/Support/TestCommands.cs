namespace Josephan.CQRS.Idempotency.UnitTests.Support;

public sealed record OrderResult(Guid OrderId, string Item);

public sealed record CreateOrderCommand(Guid CommandId, string Item, int Quantity)
    : IIdempotentCommand<OrderResult>;

public sealed record CancelOrderCommand(Guid CommandId)
    : IIdempotentCommand<string>;

public sealed record VoidCommand(Guid CommandId) : IIdempotentCommand;
