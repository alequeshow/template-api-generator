using Moq;
using Template.Application.Commands;
using Template.Application.Handlers;
using Template.Contract;
using Template.Infrastructure.Exceptions;
using Template.Model.Interfaces;

namespace Template.Application.Tests.Handlers;

public class StatusCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_Create_SetsGeneratedId()
    {
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.AddAsync(It.IsAny<Model.Status>()))
            .ReturnsAsync((Model.Status status) =>
            {
                status.Id = "status-new";
                return status;
            });
        var value = CreateStatus();

        await new StatusCommandHandler(repository.Object)
            .HandleAsync(new Command<Status>(value, CommandOperation.Create));

        Assert.Equal("status-new", value.Id);
        repository.Verify(x => x.AddAsync(It.Is<Model.Status>(s => s.Value == "online")), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Update_MapsFields()
    {
        var existing = StatusQueryHandlerTests.CreateStatus();
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        repository.Setup(x => x.UpdateAsync(existing)).ReturnsAsync(existing);
        var value = CreateStatus(existing.Id);
        value.Value = "offline";

        await new StatusCommandHandler(repository.Object)
            .HandleAsync(new Command<Status>(value, CommandOperation.Update));

        Assert.Equal("offline", existing.Value);
        repository.Verify(x => x.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_UpdateMissing_ThrowsNotFound()
    {
        var repository = new Mock<IRepository<Model.Status, string>>();
        repository.Setup(x => x.GetByIdAsync("missing")).ReturnsAsync((Model.Status)null!);

        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new StatusCommandHandler(repository.Object)
                .HandleAsync(new Command<Status>(CreateStatus("missing"), CommandOperation.Update)));
    }

    [Fact]
    public async Task HandleAsync_Delete_DeletesById()
    {
        var repository = new Mock<IRepository<Model.Status, string>>();

        await new StatusCommandHandler(repository.Object)
            .HandleAsync(new Command<Status>(CreateStatus("status-1"), CommandOperation.Delete));

        repository.Verify(x => x.DeleteAsync("status-1"), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_UnsupportedOperation_Throws()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            new StatusCommandHandler(new Mock<IRepository<Model.Status, string>>().Object)
                .HandleAsync(new Command<Status>(CreateStatus(), CommandOperation.Upsert)));
    }

    private static Status CreateStatus(string? id = null) => new()
    {
        Id = id,
        Value = "online",
        Description = "availability",
        TimeStamp = DateTime.UtcNow
    };
}
