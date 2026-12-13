using System.Text;
using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ExpenseTracker.Infrastructure.Tests.Security;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 18, 0, 0, TimeSpan.Zero);

    private static readonly JwtOptions Options = new()
    {
        Issuer = "ExpenseTracker",
        Audience = "ExpenseTracker.Client",
        SigningKey = "test-signing-key-that-is-at-least-32-bytes-long!",
        ExpirationMinutes = 60
    };

    private readonly User _user = User.Create("roberto@example.com", "hash").Value!;
    private readonly JwtTokenService _sut = new(Options, new FixedTimeProvider(Now));

    [Fact]
    public void Generate_IncludesUserIdAndEmailClaims()
    {
        var token = _sut.Generate(_user);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.AccessToken);
        Assert.Equal(_user.Id.ToString(), jwt.Subject);
        Assert.Equal(_user.Email, jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
    }

    [Fact]
    public void Generate_ExpiresAfterTheConfiguredMinutes()
    {
        var token = _sut.Generate(_user);

        Assert.Equal(Now.UtcDateTime.AddMinutes(60), token.ExpiresAtUtc);
    }

    [Fact]
    public async Task Generate_TokenIsValidForTheConfiguredKeyIssuerAndAudience()
    {
        var token = _sut.Generate(_user);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.AccessToken, ValidationParameters(Options.SigningKey));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Generate_TokenIsRejectedWithADifferentKey()
    {
        var token = _sut.Generate(_user);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.AccessToken, ValidationParameters("a-completely-different-signing-key-of-32-bytes!!"));

        Assert.False(result.IsValid);
    }

    private static TokenValidationParameters ValidationParameters(string key) => new()
    {
        ValidIssuer = Options.Issuer,
        ValidAudience = Options.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        // The token is issued at a fixed date; lifetime is covered by the expiration test.
        ValidateLifetime = false
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
