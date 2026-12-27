using Josephan.CQRS.Sample.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Josephan.CQRS.Sample.Api.Orders;

public sealed record CreateOrderRequest(string Product, int Quantity);

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", async (
            CreateOrderRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? key,
            int? delayMs,
            bool? fail,
            SimulatedFaults faults,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(key, out var commandId) || commandId == Guid.Empty)
            {
                return Results.Problem("The Idempotency-Key header must be a GUID.", statusCode: 400);
            }

            if (string.IsNullOrWhiteSpace(request.Product) || request.Quantity <= 0)
            {
                return Results.Problem("Product and a positive quantity are required.", statusCode: 400);
            }

            faults.Delay = TimeSpan.FromMilliseconds(Math.Clamp(delayMs ?? 0, 0, 10_000));
            faults.Fail = fail ?? false;

            var order = await sender.Send(
                new CreateOrderCommand(commandId, request.Product, request.Quantity), cancellationToken);

            return Results.Created($"/orders/{order.Id}", order);
        });

        app.MapGet("/orders", async (string product, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetOrdersQuery(product), cancellationToken)));
    }
}
