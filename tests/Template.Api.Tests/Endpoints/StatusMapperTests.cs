using System.Net;
using System.Net.Http.Json;
using Template.Api.Tests.TestHost;
using Template.Contract;

namespace Template.Api.Tests.Endpoints;

public class StatusMapperTests
{
    [Fact]
    public async Task StatusReadAndWriteRoutes_ReturnMappedResponses()
    {
        await using var host = await TestApiHost.CreateAsync();
        host.AddTestIdentity();

        var collection = await host.Client.GetAsync("/status");
        var single = await host.Client.GetAsync("/status/status-1");
        var created = await host.Client.PostAsJsonAsync("/status", NewStatus());
        var updated = await host.Client.PutAsJsonAsync("/status/status-1", NewStatus("status-1"));
        var deleted = await host.Client.DeleteAsync("/status/status-1");

        Assert.Equal(HttpStatusCode.OK, collection.StatusCode);
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task StatusRoutes_RequireAuthenticationAndMapMissingItems()
    {
        await using var host = await TestApiHost.CreateAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await host.Client.GetAsync("/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.Client.PostAsJsonAsync("/status", NewStatus())).StatusCode);

        host.AddTestIdentity();
        var missing = await host.Client.GetAsync("/status/missing");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private static Status NewStatus(string? id = null) => new()
    {
        Id = id,
        Value = "online",
        Description = "availability",
        TimeStamp = DateTime.UtcNow
    };
}
