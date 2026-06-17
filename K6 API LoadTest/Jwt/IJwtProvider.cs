namespace K6_API_LoadTest.Jwt;

public interface IJwtProvider
{
    string GenerateToken(Entities.User user);
}