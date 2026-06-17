using K6_API_LoadTest.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace K6_API_LoadTest.Jwt;

internal sealed class JwtProvider : IJwtProvider
{
    // Just for this demo but in real projects this is F*** (You know what i mean ☻)
    public const string SecretKey = "DmCCUM7cVpMH5OLbCMGfqu9VibN3U6Y9";
    public const string Issuer = "Joo";
    public const string Audience = "Developers";

    private static readonly JwtSecurityTokenHandler _handler = new();

    public string GenerateToken(User user)
    {
        List<Claim> claims =
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("mediatr_state", "Fucked")
        ];

        var signingCreds = new SigningCredentials(new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(SecretKey)), SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            SigningCredentials = signingCreds,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(15),
        };

        var securityToken = _handler.CreateToken(tokenDescriptor);

        return _handler.WriteToken(securityToken);
    }
}
