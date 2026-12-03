using System.Linq.Expressions;
using Moq;
using Template.Application.Handlers;
using Template.Application.Queries;
using Template.Contract;
using Template.Model.Interfaces;
using Template.Model.ValueObjects;

namespace Template.Application.Tests.Handlers;

public class UserQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_SingleUser_MapsAllFields()
    {
        var model = CreateUser();
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.GetByIdAsync("user-1")).ReturnsAsync(model);

        var result = await new UserQueryHandler(repository.Object)
            .HandleAsync(new QuerySingle<User>("user-1"));

        Assert.Equal(model.Id, result.Id);
        Assert.Equal(model.UserId.Identifier, result.UserId);
        Assert.Equal(model.Name.FirstName, result.FirstName);
        Assert.Equal(model.Name.LastName, result.LastName);
        Assert.Equal(model.Email.Value, result.Email);
        Assert.Equal(model.ActiveInfo.IsActive, result.IsActive);
        Assert.Equal(model.ActiveInfo.IsActiveFrom, result.IsActiveFrom);
        Assert.Equal(model.ActiveInfo.DeactivatedSince, result.DeactivatedSince);
    }

    [Fact]
    public async Task HandleAsync_SingleUserMissing_ThrowsNotFound()
    {
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.GetByIdAsync("missing")).ReturnsAsync((Model.User)null!);

        await Assert.ThrowsAsync<Template.Infrastructure.Exceptions.ResourceNotFoundException>(
            () => new UserQueryHandler(repository.Object).HandleAsync(new QuerySingle<User>("missing")));
    }

    [Fact]
    public async Task HandleAsync_UserCollection_MapsEveryUser()
    {
        var users = new[] { CreateUser(), CreateUser("user-2", "second") };
        var repository = new Mock<IRepository<Model.User, string>>();
        repository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.User, bool>>>()))
            .ReturnsAsync(users.AsEnumerable());

        var result = await new UserQueryHandler(repository.Object)
            .HandleAsync(new QueryMany<User>(), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal(users[0].Email.Value, result[0].Email);
        Assert.Equal(users[1].Name.FirstName, result[1].FirstName);
    }

    internal static Model.User CreateUser(string id = "user-1", string firstName = "Ada")
    {
        return new Model.User
        {
            Id = id,
            UserId = new UserIdentifier(id),
            Name = new PersonName(firstName, "Lovelace"),
            Email = new Email($"{id}@example.com"),
            ActiveInfo = new ActiveInfo()
        };
    }
}
