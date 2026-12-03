using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Template.Infrastructure.Configuration;
using Template.Security.Extensions;
using Template.Security.Interfaces;

namespace Template.Security.Tests;

public class TokenServiceTests
{
    private const string Secret = "unit-test-only-signing-key-that-is-at-least-thirty-two-bytes";
    private const string Issuer = "template-tests";
    private const string Audience = "template-api-tests";

    [Fact]
    public void GenerateAccessToken_ContainsExpectedClaimsAndValidationMetadata()
    {
        var service = CreateTokenService();
        var generated = service.GenerateAccessToken(
            "user-1",
            "ada@example.com",
            [new Claim("role", "admin")]);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(generated.Token);

        Assert.Equal("user-1", jwt.Subject);
        Assert.Equal("ada@example.com", jwt.Claims.First(x => x.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
        Assert.Contains(jwt.Claims, x => x.Type == JwtRegisteredClaimNames.Iat);
        Assert.Contains(jwt.Claims, x => x.Type == "role" && x.Value == "admin");
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Contains(Audience, jwt.Audiences);
        Assert.True(generated.ExpiresAt > DateTime.UtcNow);
        Assert.NotNull(service.ValidateToken(generated.Token));
        Assert.Equal("user-1", service.GetUserIdFromToken(generated.Token));
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsUniqueOpaqueTokenAndExpiry()
    {
        var service = CreateTokenService();

        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        Assert.NotEqual(first.Token, second.Token);
        Assert.Equal(64, Convert.FromBase64String(first.Token).Length);
        Assert.True(first.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void ValidateToken_RejectsMalformedExpiredAndWrongSignatureTokens()
    {
        var service = CreateTokenService();

        Assert.Null(service.ValidateToken("not-a-jwt"));
        Assert.Null(service.ValidateToken(CreateSignedToken(
            Secret, Issuer, Audience, DateTime.UtcNow.AddMinutes(-1))));
        Assert.Null(service.ValidateToken(CreateSignedToken(
            "a-different-unit-test-signing-key-at-least-thirty-two-bytes-long", Issuer, Audience,
            DateTime.UtcNow.AddMinutes(5))));
        Assert.Null(service.ValidateToken(CreateSignedToken(
            Secret, "wrong-issuer", Audience, DateTime.UtcNow.AddMinutes(5))));
        Assert.Null(service.ValidateToken(CreateSignedToken(
            Secret, Issuer, "wrong-audience", DateTime.UtcNow.AddMinutes(5))));
    }

    private static ITokenService CreateTokenService()
    {
        var services = new ServiceCollection();
        services.Configure<JwtSettings>(settings =>
        {
            settings.Secret = Secret;
            settings.Issuer = Issuer;
            settings.Audience = Audience;
            settings.ExpirationMinutes = 5;
            settings.RefreshTokenExpirationDays = 1;
        });
        services.AddSecurityServices();
        return services.BuildServiceProvider().GetRequiredService<ITokenService>();
    }

    private static string CreateSignedToken(string secret, string issuer, string audience, DateTime expires)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var token = new JwtSecurityToken(
            issuer,
            audience,
            [new Claim(JwtRegisteredClaimNames.Sub, "user-1")],
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
