using System.Linq.Expressions;
using Moq;
using Template.Application.Handlers;
using Template.Application.Queries;
using Template.Contract;
using Template.Infrastructure.Exceptions;
using Template.Model.Interfaces;

namespace Template.Application.Tests.Handlers;

public class StatusQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_SingleStatus_MapsFields()
    {
        var model = CreateStatus();
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.GetByIdAsync("status-1")).ReturnsAsync(model);

        var result = await new StatusQueryHandler(repository.Object)
            .HandleAsync(new QuerySingle<Status>("status-1"));

        Assert.Equal(model.Id, result.Id);
        Assert.Equal(model.Value, result.Value);
        Assert.Equal(model.Description, result.Description);
        Assert.Equal(model.TimeStamp, result.TimeStamp);
    }

    [Fact]
    public async Task HandleAsync_MissingStatus_ThrowsNotFound()
    {
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.GetByIdAsync("missing")).ReturnsAsync((Model.Status)null!);

        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new StatusQueryHandler(repository.Object).HandleAsync(new QuerySingle<Status>("missing")));
    }

    [Fact]
    public async Task HandleAsync_StatusCollection_MapsAllItems()
    {
        var items = new[] { CreateStatus(), CreateStatus("status-2", "offline") };
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.ListAsync(It.IsAny<Expression<Func<Model.Status, bool>>>()))
            .ReturnsAsync(items.AsEnumerable());

        var result = await new StatusQueryHandler(repository.Object)
            .HandleAsync(new QueryMany<Status>(), CancellationToken.None);

        Assert.Equal(new[] { "online", "offline" }, result.Select(x => x.Value));
    }

    internal static Model.Status CreateStatus(string id = "status-1", string value = "online") => new()
    {
        Id = id,
        Value = value,
        Description = "availability",
        TimeStamp = DateTime.UtcNow
    };
}
