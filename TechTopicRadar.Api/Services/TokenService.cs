using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public class TokenService : ITokenService
{
    private readonly JwtOptions _jwtOptions;
    private readonly DemoUserOptions _demoUser;
    private readonly TimeProvider _timeProvider;

    public TokenService(IOptions<JwtOptions> jwtOptions, IOptions<DemoUserOptions> demoUser, TimeProvider timeProvider)
    {
        _jwtOptions = jwtOptions.Value;
        _demoUser = demoUser.Value;
        _timeProvider = timeProvider;
    }

    public TokenResponse? CreateToken(string username, string password)
    {
        if (!IsDemoUser(username, password))
        {
            return null;
        }

        // A token stores whole seconds; cutting first keeps expiresAt in the response equal to the token's own.
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(_timeProvider.GetUtcNow().ToUnixTimeSeconds());
        var expiresAt = issuedAt.AddMinutes(_jwtOptions.TokenLifetimeMinutes);

        var description = new SecurityTokenDescriptor
        {
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, username)]),
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(_jwtOptions.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
        };

        var accessToken = new JsonWebTokenHandler().CreateToken(description);

        return new TokenResponse(accessToken, expiresAt);
    }

    // Both comparisons always run, so a wrong username takes as long as a wrong password.
    private bool IsDemoUser(string username, string password)
    {
        var usernameMatches = FixedTimeEquals(username, _demoUser.Username);
        var passwordMatches = FixedTimeEquals(password, _demoUser.Password);

        return usernameMatches && passwordMatches;
    }

    // A normal comparison stops at the first difference, so its duration hints at how much was right.
    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
}
