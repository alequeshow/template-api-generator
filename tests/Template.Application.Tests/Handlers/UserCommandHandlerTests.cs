using Moq;
using Template.Application.Commands;
using Template.Application.Handlers;
using Template.Contract;
using Template.Infrastructure.Exceptions;
using Template.Model.Interfaces;
using Template.Model.Interfaces.Validators;

namespace Template.Application.Tests.Handlers;

public class UserCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_Create_ValidatesMapsAndReturnsCreatedId()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.AddAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((Model.User user) =>
            {
                user.Id = "new-user";
                return user;
            });
        var validator = ValidValidator();
        var payload = CreateContractUser();
        payload.Id = null;

        var result = await new UserCommandHandler(repository.Object, validator.Object)
            .HandleAsync(new Command<User>(payload, CommandOperation.Create));

        Assert.Equal("new-user", payload.Id);
        Assert.Equal("new-user", result.Data!.Id);
        repository.Verify(x => x.AddAsync(It.Is<Model.User>(u =>
            u.UserId.Identifier == "ada" &&
            u.Name.FirstName == "Ada" &&
            u.Email.Value == "ada@example.com")), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Update_MapsFieldsAndDeactivatesWhenRequested()
    {
        var existing = UserQueryHandlerTests.CreateUser();
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.GetByIdAsync("user-1")).ReturnsAsync(existing);
        repository.Setup(x => x.UpdateAsync(existing)).ReturnsAsync(existing);
        var validator = ValidValidator();
        var payload = CreateContractUser();
        payload.Id = "user-1";
        payload.IsActive = false;

        await new UserCommandHandler(repository.Object, validator.Object)
            .HandleAsync(new Command<User>(payload, CommandOperation.Update));

        Assert.Equal("ada", existing.UserId.Identifier);
        Assert.False(existing.ActiveInfo.IsActive);
        Assert.NotNull(existing.ActiveInfo.DeactivatedSince);
        validator.Verify(x => x.ValidateForUpdateAsync(existing), Times.Once);
        repository.Verify(x => x.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_UpdateMissing_ThrowsNotFound()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.GetByIdAsync("missing")).ReturnsAsync((Model.User)null!);

        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new UserCommandHandler(repository.Object, ValidValidator().Object)
                .HandleAsync(new Command<User>(CreateContractUser("missing"), CommandOperation.Update)));
    }

    [Fact]
    public async Task HandleAsync_Delete_DeletesById()
    {
        var repository = new Mock<IRepository<Model.User, string>>();

        await new UserCommandHandler(repository.Object, ValidValidator().Object)
            .HandleAsync(new Command<User>(CreateContractUser("user-1"), CommandOperation.Delete));

        repository.Verify(x => x.DeleteAsync("user-1"), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_UnsupportedOperation_Throws()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            new UserCommandHandler(
                new Mock<IRepository<Model.User, string>>().Object,
                ValidValidator().Object)
                .HandleAsync(new Command<User>(CreateContractUser(), CommandOperation.Upsert)));
    }

    private static Mock<IUserValidator> ValidValidator()
    {
        var validator = new Mock<IUserValidator>();
        validator.Setup(x => x.ValidateForAddAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((IEnumerable<Model.ValueObjects.Error>?)null);
        validator.Setup(x => x.ValidateForUpdateAsync(It.IsAny<Model.User>()))
            .ReturnsAsync((IEnumerable<Model.ValueObjects.Error>?)null);
        return validator;
    }

    private static User CreateContractUser(string id = "new-user") => new()
    {
        Id = id,
        UserId = "ada",
        FirstName = "Ada",
        LastName = "Lovelace",
        Email = "ada@example.com",
        IsActive = true
    };
}
