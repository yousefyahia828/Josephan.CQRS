using MediatR;

namespace K6_API_LoadTest.MediatR.Login;

public sealed record MediatrLoginUserCommand(
    string Email,
    string Password) : IRequest<string?>;
