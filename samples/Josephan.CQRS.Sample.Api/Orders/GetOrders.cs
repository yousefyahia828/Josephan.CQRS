using Josephan.CQRS.Sample.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Josephan.CQRS.Sample.Api.Orders;

public sealed record GetOrdersQuery(string Product) : IQuery<List<OrderResponse>>;

public sealed class GetOrdersHandler(AppDbContext context)
    : IQueryHandler<GetOrdersQuery, List<OrderResponse>>
{
    public Task<List<OrderResponse>> Handle(GetOrdersQuery query, CancellationToken cancellationToken)
        => context.Orders
            .Where(o => o.Product == query.Product)
            .Select(o => new OrderResponse(o.Id, o.Product, o.Quantity))
            .ToListAsync(cancellationToken);
}
