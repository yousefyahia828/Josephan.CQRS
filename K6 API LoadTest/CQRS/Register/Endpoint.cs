using Carter;
using Josephan.CQRS;

namespace K6_API_LoadTest.CQRS.Register;

public sealed class Endpoint : ICarterModule
{
    public sealed record Request(string Email, string Password);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("register", async (Request request, ISender sender) =>
        {
            Guid id = await sender.Send(new RegisterUserCommand(request.Email, request.Password));

            return Results.Ok(id);
        });
    }
}
