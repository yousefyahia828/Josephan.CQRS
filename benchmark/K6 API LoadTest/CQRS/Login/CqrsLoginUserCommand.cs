using Josephan.CQRS;

namespace K6_API_LoadTest.CQRS.Login;

public sealed record CqrsLoginUserCommand(
    string Email,
    string Password) : ICommand<string?>;
