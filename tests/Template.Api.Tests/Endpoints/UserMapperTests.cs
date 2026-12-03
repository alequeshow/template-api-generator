using System.Net;
using System.Net.Http.Json;
using Template.Api.Tests.TestHost;
using Template.Contract;
using Template.Contract.Common;

namespace Template.Api.Tests.Endpoints;

public class UserMapperTests
{
    [Fact]
    public async Task UserReadAndWriteRoutes_ReturnMappedResponses()
    {
        await using var host = await TestApiHost.CreateAsync();
        host.AddTestIdentity();

        var collection = await host.Client.GetAsync("/user");
        var single = await host.Client.GetAsync("/user/user-1");
        var created = await host.Client.PostAsJsonAsync("/user", NewUser());
        var createdResult = await created.Content.ReadFromJsonAsync<Result<string>>();
        var updated = await host.Client.PutAsJsonAsync("/user/user-1", NewUser("user-1"));
        var deleted = await host.Client.DeleteAsync("/user/user-1");

        Assert.Equal(HttpStatusCode.OK, collection.StatusCode);
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("user-created", createdResult!.Data);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task UserRoutes_PreserveAuthorizationAndNotFoundBehavior()
    {
        await using var host = await TestApiHost.CreateAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await host.Client.GetAsync("/user")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.Client.GetAsync("/user/user-1")).StatusCode);

        host.AddTestIdentity();
        var missing = await host.Client.GetAsync("/user/missing");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task CreateUserRoute_RemainsAnonymous()
    {
        await using var host = await TestApiHost.CreateAsync();

        var response = await host.Client.PostAsJsonAsync("/user", NewUser());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static User NewUser(string? id = null) => new()
    {
        Id = id,
        UserId = "ada",
        FirstName = "Ada",
        LastName = "Lovelace",
        Email = "ada@example.com",
        IsActive = true
    };
}
