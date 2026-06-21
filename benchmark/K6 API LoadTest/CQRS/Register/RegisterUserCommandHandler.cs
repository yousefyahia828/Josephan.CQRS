using Josephan.CQRS;
using K6_API_LoadTest.Database;

namespace K6_API_LoadTest.CQRS.Register;

public sealed class RegisterUserCommandHandler(
    ApplicationDbContext dbContext)
    : ICommandHandler<RegisterUserCommand, Guid>
{
    public async Task<Guid> Handle(
        RegisterUserCommand command,
        CancellationToken cancellationToken)
    {
        // Assume Happy Path (No Validation)

        var user = new Entities.User
        {
            Id = Guid.CreateVersion7(),
            Email = command.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(command.Password)
        };

        await dbContext.Users.AddAsync(user, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}