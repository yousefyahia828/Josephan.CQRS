using Josephan.CQRS.Idempotency;
using Josephan.CQRS.Sample.Api.Data;
using Josephan.CQRS.Sample.Api.Infrastructure;

namespace Josephan.CQRS.Sample.Api.Orders;

public sealed record CreateOrderCommand(Guid CommandId, string Product, int Quantity)
    : IIdempotentCommand<OrderResponse>;

public sealed record OrderResponse(Guid Id, string Product, int Quantity);

public sealed class CreateOrderHandler(AppDbContext context, SimulatedFaults faults)
    : ICommandHandler<CreateOrderCommand, OrderResponse>
{
    public async Task<OrderResponse> Handle(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var order = new Order { Id = Guid.NewGuid(), Product = command.Product, Quantity = command.Quantity };
        context.Orders.Add(order);

        // Saved before the simulated problems, to show that the rollback removes the row.
        await context.SaveChangesAsync(cancellationToken);
        await Task.Delay(faults.Delay, cancellationToken);

        if (faults.Fail)
        {
            throw new InvalidOperationException("Simulated failure.");
        }

        return new OrderResponse(order.Id, order.Product, order.Quantity);
    }
}
