using K6_API_LoadTest.Database;
using K6_API_LoadTest.Jwt;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace K6_API_LoadTest.MediatR.Login;

public sealed class MediatrLoginUserCommandHandler(
    ApplicationDbContext dbContext,
    IJwtProvider jwtProvider)
    : IRequestHandler<MediatrLoginUserCommand, string?>
{
    public async Task<string?> Handle(
        MediatrLoginUserCommand request,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (user is null ||
            !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        return jwtProvider.GenerateToken(user);
    }
}