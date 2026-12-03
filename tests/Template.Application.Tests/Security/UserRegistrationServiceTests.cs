using System.Linq.Expressions;
using Microsoft.Extensions.Logging;
using Moq;
using Template.Application.Interfaces.Security;
using Template.Application.Security;
using Template.Contract.Authentication;
using Template.Model;
using Template.Model.Interfaces;
using Template.Model.Interfaces.Validators;
using Template.Model.ValueObjects;
using Template.Security.Interfaces;

namespace Template.Application.Tests.Security;

public class UserRegistrationServiceTests
{
    [Fact]
    public async Task RegisterUserAsync_NewUser_CreatesUserAndCredentials()
    {
        var userRepository = new Mock<IRepository<User, string>>();
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(Array.Empty<User>());
        userRepository.Setup(x => x.AddAsync(It.IsAny<User>()))
            .ReturnsAsync((User user) =>
            {
                user.Id = "user-1";
                return user;
            });
        var accessRepository = new Mock<IRepository<UserAccessInfo, string>>();
        accessRepository.Setup(x => x.AddAsync(It.IsAny<UserAccessInfo>()))
            .ReturnsAsync((UserAccessInfo access) =>
            {
                access.Id = "access-1";
                return access;
            });
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
            .ReturnsAsync((IEnumerable<Error>?)null);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.HashPassword("secret")).Returns("hashed");

        var service = CreateService(validator, userRepository, accessRepository, hasher);
        var result = await service.RegisterUserAsync(Request());

        Assert.True(result.IsSuccessful);
        Assert.Equal("user-1", result.UserId);
        Assert.Equal(UserRegistrationStatus.Success, result.Status);
        accessRepository.Verify(x => x.AddAsync(It.Is<UserAccessInfo>(a =>
            a.UserId == "user-1" && a.PasswordHash == "hashed")), Times.Once);
    }

    [Fact]
    public async Task RegisterUserAsync_InvalidRequest_ThrowsArgumentException()
    {
        var service = CreateService();
        var request = Request();
        request.Password = " ";

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterUserAsync(request));
    }

    [Fact]
    public async Task RegisterUserAsync_ValidationFailureWithNoExistingUser_ReturnsPartialMatch()
    {
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
            .ReturnsAsync(new[] { new Error("InvalidEmail", "Invalid email") });
        var service = CreateService(validator);

        var result = await service.RegisterUserAsync(Request());

        Assert.False(result.IsSuccessful);
        Assert.Equal(UserRegistrationStatus.PartialMatchRequiresReset, result.Status);
        Assert.Equal("Username or email is already associated with an account.", result.Message);
    }

    [Fact]
    public async Task RegisterUserAsync_RepositoryFailure_Rethrows()
    {
        var userRepository = new Mock<IRepository<User, string>>();
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(Array.Empty<User>());
        userRepository.Setup(x => x.AddAsync(It.IsAny<User>()))
            .ThrowsAsync(new InvalidOperationException("repository failed"));
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
            .ReturnsAsync((IEnumerable<Error>?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(validator, userRepository).RegisterUserAsync(Request()));
    }

    [Fact]
    public async Task RegisterUserAsync_ExistingUserWithoutCredentials_CompletesRegistration()
    {
        var existing = CreateExistingUser();
        existing.ActiveInfo.Deactivate();
        var userRepository = new Mock<IRepository<User, string>>();
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(new[] { existing }.AsEnumerable());
        userRepository.Setup(x => x.UpdateAsync(existing)).ReturnsAsync(existing);
        var accessRepository = new Mock<IRepository<UserAccessInfo, string>>();
        accessRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<UserAccessInfo, bool>>>()))
            .ReturnsAsync(Array.Empty<UserAccessInfo>());
        accessRepository.Setup(x => x.AddAsync(It.IsAny<UserAccessInfo>()))
            .ReturnsAsync((UserAccessInfo access) => access);
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
            .ReturnsAsync(new[] { new Error("NotUnique", "existing account") });

        var result = await CreateService(validator, userRepository, accessRepository)
            .RegisterUserAsync(Request());

        Assert.True(result.IsSuccessful);
        Assert.Equal(UserRegistrationStatus.Success, result.Status);
        Assert.True(existing.ActiveInfo.IsActive);
        userRepository.Verify(x => x.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task RegisterUserAsync_AlreadyRegisteredUser_ReturnsConflictStatus()
    {
        var existing = CreateExistingUser();
        var userRepository = new Mock<IRepository<User, string>>();
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(new[] { existing }.AsEnumerable());
        var accessRepository = new Mock<IRepository<UserAccessInfo, string>>();
        accessRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<UserAccessInfo, bool>>>()))
            .ReturnsAsync(new[] { new UserAccessInfo
            {
                Id = "access-1",
                UserId = existing.Id,
                PasswordHash = "hashed"
            } }.AsEnumerable());
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
            .ReturnsAsync(new[] { new Error("NotUnique", "existing account") });

        var result = await CreateService(validator, userRepository, accessRepository)
            .RegisterUserAsync(Request());

        Assert.False(result.IsSuccessful);
        Assert.Equal(UserRegistrationStatus.UserAlreadyRegistered, result.Status);
    }

    [Fact]
    public async Task IsUsernameOrEmailAvailableAsync_ReturnsWhetherBothAreFree()
    {
        var userRepository = new Mock<IRepository<User, string>>();
        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(Array.Empty<User>());

        Assert.True(await CreateService(userRepository: userRepository)
            .IsUsernameOrEmailAvailableAsync("ada", "ada@example.com"));

        userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
            .ReturnsAsync(new[] { CreateExistingUser() });
        Assert.False(await CreateService(userRepository: userRepository)
            .IsUsernameOrEmailAvailableAsync("ada", "ada@example.com"));
    }

    private static IUserRegistrationService CreateService(
        Mock<IUserValidator>? validator = null,
        Mock<IRepository<User, string>>? userRepository = null,
        Mock<IRepository<UserAccessInfo, string>>? accessRepository = null,
        Mock<IPasswordHasher>? hasher = null)
    {
        if (validator is null)
        {
            validator = new Mock<IUserValidator>();
            validator.Setup(x => x.ValidateForAddAsync(It.IsAny<User>()))
                .ReturnsAsync((IEnumerable<Error>?)null);
        }

        if (userRepository is null)
        {
            userRepository = new Mock<IRepository<User, string>>();
            userRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<User, bool>>>()))
                .ReturnsAsync(Array.Empty<User>());
            userRepository.Setup(x => x.AddAsync(It.IsAny<User>()))
                .ReturnsAsync((User user) =>
                {
                    user.Id = "user-1";
                    return user;
                });
        }

        if (accessRepository is null)
        {
            accessRepository = new Mock<IRepository<UserAccessInfo, string>>();
            accessRepository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<UserAccessInfo, bool>>>()))
                .ReturnsAsync(Array.Empty<UserAccessInfo>());
            accessRepository.Setup(x => x.AddAsync(It.IsAny<UserAccessInfo>()))
                .ReturnsAsync((UserAccessInfo access) => access);
        }

        if (hasher is null)
        {
            hasher = new Mock<IPasswordHasher>();
            hasher.Setup(x => x.HashPassword(It.IsAny<string>())).Returns("hashed");
        }

        return new UserRegistrationService(
            validator.Object, userRepository.Object, accessRepository.Object, hasher.Object,
            Mock.Of<ILogger<UserRegistrationService>>());
    }

    private static UserRegistrationRequest Request() => new()
    {
        UserIdentifier = "ada",
        FirstName = "Ada",
        LastName = "Lovelace",
        Email = "ada@example.com",
        Password = "secret"
    };

    private static User CreateExistingUser() => new()
    {
        Id = "user-1",
        UserId = new UserIdentifier("ada"),
        Name = new PersonName("Ada", "Lovelace"),
        Email = new Email("ada@example.com"),
        ActiveInfo = new ActiveInfo()
    };
}
