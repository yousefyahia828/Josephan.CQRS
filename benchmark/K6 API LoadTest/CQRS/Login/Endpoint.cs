using Carter;
using Josephan.CQRS;

namespace K6_API_LoadTest.CQRS.Login;

public sealed class Endpoint : ICarterModule
{
    public sealed record Request(string Email, string Password);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("cqrs-login", async (Request request, ISender sender) =>
        {
            string? token = await sender.Send(new CqrsLoginUserCommand(request.Email, request.Password));

            return token is null ? Results.Unauthorized() : Results.Ok(token);
        });
    }
}
