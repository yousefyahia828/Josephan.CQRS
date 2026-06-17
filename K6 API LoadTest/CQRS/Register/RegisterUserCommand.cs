using Josephan.CQRS;

namespace K6_API_LoadTest.CQRS.Register;

public sealed record RegisterUserCommand(
    string Email,
    string Password) : ICommand<Guid>;
