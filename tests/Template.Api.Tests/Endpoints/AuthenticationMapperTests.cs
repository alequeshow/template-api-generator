using System.Net;
using System.Net.Http.Json;
using Moq;
using Template.Api.Tests.TestHost;
using Template.Contract.Authentication;

namespace Template.Api.Tests.Endpoints;

public class AuthenticationMapperTests
{
    [Fact]
    public async Task AnonymousAuthenticationEndpoints_ReturnExpectedSuccessResponses()
    {
        await using var host = await TestApiHost.CreateAsync();

        var registration = await host.Client.PostAsJsonAsync("/auth/register", new UserRegistrationRequest
        {
            UserIdentifier = "ada",
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com",
            Password = "secret"
        });
        var token = await host.Client.PostAsJsonAsync("/auth/token",
            new UserCredentialsRequest { UserIdentifier = "ada", Password = "secret" });
        var refresh = await host.Client.PostAsJsonAsync("/auth/token/refresh",
            new RefreshTokenRequest { Token = "access", RefreshToken = "refresh" });

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.Equal(HttpStatusCode.OK, token.StatusCode);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task RegistrationStatus_MapsAlreadyRegisteredAndInvalidData()
    {
        await using var host = await TestApiHost.CreateAsync((registration, _) =>
        {
            registration.Setup(x => x.RegisterUserAsync(
                    It.IsAny<UserRegistrationRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserRegistrationResult
                {
                    Status = UserRegistrationStatus.UserAlreadyRegistered,
                    Message = "already registered"
                });
        });
        var request = new UserRegistrationRequest
        {
            UserIdentifier = "ada",
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com",
            Password = "secret"
        };

        var conflict = await host.Client.PostAsJsonAsync("/auth/register", request);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        host.RegistrationService.Setup(x => x.RegisterUserAsync(
                It.IsAny<UserRegistrationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserRegistrationResult
            {
                Status = UserRegistrationStatus.InvalidData,
                Message = "invalid"
            });
        var invalid = await host.Client.PostAsJsonAsync("/auth/register", request);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task ProtectedAuthenticationEndpoints_RequireAuthenticationAndSucceedWhenAuthenticated()
    {
        await using var host = await TestApiHost.CreateAsync();

        var anonymousRevoke = await host.Client.PostAsync("/auth/token/revoke", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousRevoke.StatusCode);

        host.AddTestIdentity();
        var revoke = await host.Client.PostAsync("/auth/token/revoke", null);
        var userInfo = await host.Client.PostAsync("/auth/userinfo", null);

        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        Assert.Equal(HttpStatusCode.OK, userInfo.StatusCode);
    }

    [Fact]
    public async Task AuthenticationFailure_IsMappedToUnauthorized()
    {
        await using var host = await TestApiHost.CreateAsync((_, authentication) =>
        {
            authentication.Setup(x => x.GetTokenAsync(
                    It.IsAny<UserCredentialsRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UnauthorizedAccessException());
        });

        var response = await host.Client.PostAsJsonAsync("/auth/token",
            new UserCredentialsRequest { UserIdentifier = "ada", Password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
