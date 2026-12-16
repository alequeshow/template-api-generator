using System.Linq.Expressions;
using Moq;
using Template.Application.Validators;
using Template.Model.Interfaces;
using Template.Model.ValueObjects;

namespace Template.Application.Tests.Validators;

public class UserValidatorTests
{
    [Fact]
    public async Task ValidateForAddAsync_ValidEmailIdentifier_ReturnsNull()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(false);
        var user = CreateUser();
        user.UserId = new UserIdentifier("Ada.Lovelace@Example.com");

        var result = await new UserValidator(repository.Object).ValidateForAddAsync(user);

        Assert.Null(result);
    }

    [Fact]
    public async Task ValidateForAddAsync_ValidUniqueUser_ReturnsNull()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(false);

        var result = await new UserValidator(repository.Object).ValidateForAddAsync(CreateUser());

        Assert.Null(result);
    }

    [Fact]
    public async Task ValidateForAddAsync_InvalidAndDuplicateValues_ReturnsErrors()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(true);
        var user = CreateUser();
        user.Email = new Email("not-an-email");
        user.UserId = new UserIdentifier("bad user");
        user.Name = new PersonName("", "Lovelace");

        var errors = (await new UserValidator(repository.Object).ValidateForAddAsync(user))!.ToArray();

        Assert.Contains(errors, x => x.Key == "InvalidEmail");
        Assert.Contains(errors, x => x.Key == "InvalidUserId");
        Assert.Contains(errors, x => x.Key == "InvalidPersonName");
    }

    [Fact]
    public async Task ValidateForAddAsync_DuplicateEmailAndIdentifier_ReturnsUniquenessErrors()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(true);

        var errors = (await new UserValidator(repository.Object).ValidateForAddAsync(CreateUser()))!.ToArray();

        Assert.Contains(errors, x => x.Key == "EmailNotUnique");
        Assert.Contains(errors, x => x.Key == "UserIdNotUnique");
    }

    [Fact]
    public async Task ValidateForAddAsync_IdentifierMatchesAnotherUsersEmail_ReturnsUserIdNotUnique()
    {
        var existingUser = CreateUser();
        existingUser.Email = new Email("ada.lovelace@example.com");
        var repository = CreateRepository(existingUser);
        var user = CreateUser();
        user.Id = null!;
        user.UserId = new UserIdentifier(existingUser.Email.Value);

        var errors = (await new UserValidator(repository.Object).ValidateForAddAsync(user))!.ToArray();

        Assert.Contains(errors, x => x.Key == "UserIdNotUnique");
    }

    [Fact]
    public async Task ValidateForAddAsync_EmailMatchesAnotherUsersIdentifier_ReturnsEmailNotUnique()
    {
        var existingUser = CreateUser();
        existingUser.UserId = new UserIdentifier("ada.lovelace@example.com");
        var repository = CreateRepository(existingUser);
        var user = CreateUser();
        user.Id = null!;
        user.Email = new Email(existingUser.UserId.Identifier);

        var errors = (await new UserValidator(repository.Object).ValidateForAddAsync(user))!.ToArray();

        Assert.Contains(errors, x => x.Key == "EmailNotUnique");
    }

    [Fact]
    public async Task ValidateForUpdateAsync_UnchangedIdentifierAndUniqueEmail_ReturnsNull()
    {
        var user = CreateUser();
        user.UserId = new UserIdentifier("Ada.Lovelace@Example.com");
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(false);
        repository.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var result = await new UserValidator(repository.Object).ValidateForUpdateAsync(user);

        Assert.Null(result);
    }

    [Fact]
    public async Task ValidateForUpdateAsync_ChangedIdentifierOrDuplicateEmail_ReturnsErrors()
    {
        var user = CreateUser();
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(true);
        repository.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync((Model.User)null!);
        user.UserId = new UserIdentifier("changed");

        var errors = (await new UserValidator(repository.Object).ValidateForUpdateAsync(user))!.ToArray();

        Assert.Contains(errors, x => x.Key == "EmailNotUnique");
        Assert.Contains(errors, x => x.Key == "ChangedUserIdentifier");
    }

    [Fact]
    public async Task ValidateForUpdateAsync_EmailMatchesAnotherUsersIdentifier_ReturnsEmailNotUnique()
    {
        var user = CreateUser();
        var anotherUser = CreateUser();
        anotherUser.Id = "user-2";
        anotherUser.UserId = new UserIdentifier("ada@example.com");
        var repository = CreateRepository(user, anotherUser);
        repository.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);
        user.Email = new Email(anotherUser.UserId.Identifier);

        var errors = (await new UserValidator(repository.Object).ValidateForUpdateAsync(user))!.ToArray();

        Assert.Contains(errors, x => x.Key == "EmailNotUnique");
    }

    [Fact]
    public async Task ValidateForUpdateAsync_OwnIdentifierMatchesEmail_ReturnsNull()
    {
        var user = CreateUser();
        user.UserId = new UserIdentifier("ada@example.com");
        user.Email = new Email(user.UserId.Identifier);
        var repository = CreateRepository(user);
        repository.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var result = await new UserValidator(repository.Object).ValidateForUpdateAsync(user);

        Assert.Null(result);
    }

    private static Mock<IRepository<Model.User, string>> CreateRepository(params Model.User[] users)
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ExistsAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .Returns<Expression<Func<Model.User, bool>>>(predicate =>
                Task.FromResult(users.AsQueryable().Any(predicate)));
        return repository;
    }

    private static Model.User CreateUser() => new()
    {
        Id = "user-1",
        UserId = new UserIdentifier("ada"),
        Name = new PersonName("Ada", "Lovelace"),
        Email = new Email("ada@example.com"),
        ActiveInfo = new ActiveInfo()
    };
}
