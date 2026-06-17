using Carter;
using MediatR;

namespace K6_API_LoadTest.MediatR.Login;

public sealed class Endpoint : ICarterModule
{
    public sealed record Request(string Email, string Password);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("mediatr-login", async (Request request, ISender sender) =>
        {
            string? token = await sender.Send(new MediatrLoginUserCommand(request.Email, request.Password));

            return token is null ? Results.Unauthorized() : Results.Ok(token);
        });
    }
}
