using System.Linq.Expressions;
using System.Security.Claims;
using Moq;
using Template.Application.Security;
using Template.Contract.Authentication;
using Template.Model.Interfaces;
using Template.Model.ValueObjects;
using Template.Security;
using Template.Security.Interfaces;

namespace Template.Application.Tests.Security;

public class AuthenticationServiceTests
{
    [Fact]
    public async Task GetTokenAsync_ValidCredentials_ReturnsTokensAndUpdatesAccessInfo()
    {
        var user = CreateUser();
        var access = CreateAccessInfo();
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(new[] { user }.AsEnumerable());
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { access }.AsEnumerable());
        accesses.Setup(x => x.UpdateAsync(access)).ReturnsAsync(access);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.VerifyPassword("secret", "hashed")).Returns(true);
        var tokens = TokenServiceMock();

        var result = await new AuthenticationService(users.Object, accesses.Object, tokens.Object, hasher.Object)
            .GetTokenAsync(new UserCredentialsRequest { UserIdentifier = "ada", Password = "secret" });

        Assert.Equal("access-token", result.Token);
        Assert.Equal("refresh-token", result.RefreshToken);
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal("refresh-token", access.RefreshToken);
        Assert.NotNull(access.LastLoginAt);
        accesses.Verify(x => x.UpdateAsync(access), Times.Once);
    }

    [Fact]
    public async Task GetTokenAsync_UnknownUser_RejectsCredentials()
    {
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(Array.Empty<Model.User>());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(users: users.Object).GetTokenAsync(
                new UserCredentialsRequest { UserIdentifier = "missing", Password = "secret" }));
    }

    [Fact]
    public async Task GetTokenAsync_WrongPassword_RejectsCredentials()
    {
        var user = CreateUser();
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(new[] { user }.AsEnumerable());
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { CreateAccessInfo() }.AsEnumerable());
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.VerifyPassword("wrong", "hashed")).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(users.Object, accesses.Object, hasher: hasher.Object)
                .GetTokenAsync(new UserCredentialsRequest { UserIdentifier = "ada", Password = "wrong" }));
    }

    [Fact]
    public async Task GetTokenAsync_InactiveUser_RejectsCredentials()
    {
        var inactive = CreateUser();
        inactive.ActiveInfo.Deactivate();
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(new[] { inactive }.AsEnumerable());

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(users: users.Object).GetTokenAsync(
                new UserCredentialsRequest { UserIdentifier = "ada", Password = "secret" }));

        Assert.Equal("User account is not active", exception.Message);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidRefreshToken_RotatesAndReturnsTokens()
    {
        var user = CreateUser();
        var access = CreateAccessInfo();
        access.RefreshToken = "refresh-old";
        access.RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(10);
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { access }.AsEnumerable());
        accesses.Setup(x => x.UpdateAsync(access)).ReturnsAsync(access);
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);
        var tokens = TokenServiceMock();
        tokens.Setup(x => x.GetUserIdFromToken("valid-token")).Returns(user.Id);

        var result = await CreateService(users: users.Object, accesses: accesses.Object, tokens: tokens.Object)
            .RefreshTokenAsync(new RefreshTokenRequest { Token = "valid-token", RefreshToken = "refresh-old" });

        Assert.Equal("access-token", result.Token);
        Assert.Equal("refresh-token", result.RefreshToken);
        Assert.Equal("refresh-token", access.RefreshToken);
        accesses.Verify(x => x.UpdateAsync(access), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_InvalidRefreshToken_RejectsRequest()
    {
        var access = CreateAccessInfo();
        access.RefreshToken = "different";
        access.RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(10);
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { access }.AsEnumerable());
        var tokens = TokenServiceMock();
        tokens.Setup(x => x.GetUserIdFromToken("valid-token")).Returns("user-1");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(accesses: accesses.Object, tokens: tokens.Object)
                .RefreshTokenAsync(new RefreshTokenRequest { Token = "valid-token", RefreshToken = "wrong" }));
    }

    [Fact]
    public async Task RefreshTokenAsync_InvalidAccessToken_RejectsRequest()
    {
        var tokens = TokenServiceMock();
        tokens.Setup(x => x.GetUserIdFromToken("bad-token")).Returns((string?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(tokens: tokens.Object)
                .RefreshTokenAsync(new RefreshTokenRequest { Token = "bad-token", RefreshToken = "refresh" }));
    }

    [Fact]
    public async Task RevokeTokenAsync_UserId_ClearsStoredRefreshToken()
    {
        var access = CreateAccessInfo();
        access.RefreshToken = "refresh";
        access.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(1);
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { access }.AsEnumerable());
        accesses.Setup(x => x.UpdateAsync(access)).ReturnsAsync(access);

        await CreateService(accesses: accesses.Object).RevokeTokenAsync("user-1");

        Assert.Null(access.RefreshToken);
        Assert.Null(access.RefreshTokenExpiresAt);
        accesses.Verify(x => x.UpdateAsync(access), Times.Once);
    }

    [Fact]
    public async Task RevokeTokenAsync_NoStoredCredentials_DoesNotUpdateRepository()
    {
        var accesses = new Mock<IRepository<Model.UserAccessInfo, string>>();
        accesses.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.UserAccessInfo, bool>>>()))
            .ReturnsAsync(Array.Empty<Model.UserAccessInfo>());

        await CreateService(accesses: accesses.Object).RevokeTokenAsync("user-1");

        accesses.Verify(x => x.UpdateAsync(It.IsAny<Model.UserAccessInfo>()), Times.Never);
    }

    [Fact]
    public async Task RevokeTokenAsync_PrincipalWithoutIdentifier_RejectsRequest()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService().RevokeTokenAsync(new ClaimsPrincipal(new ClaimsIdentity())));
    }

    [Fact]
    public async Task ValidateTokenAsync_ReturnsUserIdFromTokenService()
    {
        var tokens = TokenServiceMock();
        tokens.Setup(x => x.GetUserIdFromToken("token")).Returns("user-1");

        var result = await CreateService(tokens: tokens.Object).ValidateTokenAsync("token");

        Assert.Equal("user-1", result);
    }

    [Fact]
    public async Task GetUserInfoAsync_MapsUserForAuthenticatedPrincipal()
    {
        var user = CreateUser();
        var users = new Mock<IRepository<Model.User, string>>();
        users.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id)], "test"));

        var result = await CreateService(users: users.Object).GetUserInfoAsync(context);

        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Email.Value, result.Email);
        Assert.Equal(user.ActiveInfo.IsActive, result.IsActive);
    }

    [Fact]
    public async Task GetUserInfoAsync_PrincipalWithoutIdentifier_RejectsRequest()
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService().GetUserInfoAsync(context));
    }

    private static AuthenticationService CreateService(
        IRepository<Model.User, string>? users = null,
        IRepository<Model.UserAccessInfo, string>? accesses = null,
        ITokenService? tokens = null,
        IPasswordHasher? hasher = null)
    {
        return new AuthenticationService(
            users ?? new Mock<IRepository<Model.User, string>>().Object,
            accesses ?? new Mock<IRepository<Model.UserAccessInfo, string>>().Object,
            tokens ?? TokenServiceMock().Object,
            hasher ?? Mock.Of<IPasswordHasher>());
    }

    private static Mock<ITokenService> TokenServiceMock()
    {
        var tokens = new Mock<ITokenService>();
        tokens.Setup(x => x.GenerateAccessToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<Claim>?>()))
            .Returns(new TokenResult { Token = "access-token", ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
        tokens.Setup(x => x.GenerateRefreshToken())
            .Returns(new TokenResult { Token = "refresh-token", ExpiresAt = DateTime.UtcNow.AddDays(1) });
        return tokens;
    }

    private static Model.User CreateUser() => new()
    {
        Id = "user-1",
        UserId = new UserIdentifier("ada"),
        Name = new PersonName("Ada", "Lovelace"),
        Email = new Email("ada@example.com"),
        ActiveInfo = new ActiveInfo()
    };

    private static Model.UserAccessInfo CreateAccessInfo() => new()
    {
        Id = "access-1",
        UserId = "user-1",
        PasswordHash = "hashed"
    };
}
