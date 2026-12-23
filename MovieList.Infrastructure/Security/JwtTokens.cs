using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Infrastructure.Security;

public sealed class JwtTokens : ITokenIssuer
{
    private const string Issuer = "movie-list-api";
    private const string Audience = "movie-list-web";
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    private readonly SymmetricSecurityKey _key;

    public JwtTokens(string? signingKey)
    {
        if (signingKey is null || Encoding.UTF8.GetByteCount(signingKey) < 32)
            throw new InvalidOperationException("JWT_SIGNING_KEY must be set to a random value of at least 32 bytes.");
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }

    public TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = JwtRegisteredClaimNames.Name,
    };

    public string Issue(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = Audience,
        Expires = DateTime.UtcNow.Add(Lifetime),
        SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
        Subject = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.Username),
        ]),
    });
}
