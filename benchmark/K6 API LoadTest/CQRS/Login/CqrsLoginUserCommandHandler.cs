using Josephan.CQRS;
using K6_API_LoadTest.Database;
using K6_API_LoadTest.Jwt;
using Microsoft.EntityFrameworkCore;

namespace K6_API_LoadTest.CQRS.Login;

public sealed class CqrsLoginUserCommandHandler(
    ApplicationDbContext dbContext,
    IJwtProvider jwtProvider)
    : ICommandHandler<CqrsLoginUserCommand, string?>
{
    public async Task<string?> Handle(
        CqrsLoginUserCommand command,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == command.Email, cancellationToken);

        if (user is null ||
            !BCrypt.Net.BCrypt.Verify(command.Password, user.PasswordHash))
        {
            return null;
        }

        return jwtProvider.GenerateToken(user);
    }
}