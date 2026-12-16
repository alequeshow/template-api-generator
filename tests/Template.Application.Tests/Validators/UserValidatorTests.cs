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

    private static Model.User CreateUser() => new()
    {
        Id = "user-1",
        UserId = new UserIdentifier("ada"),
        Name = new PersonName("Ada", "Lovelace"),
        Email = new Email("ada@example.com"),
        ActiveInfo = new ActiveInfo()
    };
}
