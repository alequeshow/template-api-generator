using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Template.Api.Handlers;
using Template.Contract.Common;
using Template.Infrastructure.Exceptions;

namespace Template.Api.Tests.Handlers;

public class ApiHandlerTests
{
    [Fact]
    public async Task HandleEndpointAsync_MapsArgumentApplicationAndNotFoundErrors()
    {
        await AssertStatusAsync(
            () => throw new ArgumentException("invalid input"),
            StatusCodes.Status400BadRequest,
            "invalid input");
        await AssertStatusAsync(
            () => throw new ApplicationErrorException([new Error("Invalid", "invalid value")]),
            StatusCodes.Status400BadRequest,
            "invalid value");
        await AssertStatusAsync(
            () => throw new ResourceNotFoundException(),
            StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task HandleEndpointAsync_MapsUnauthorizedAndUnexpectedErrors()
    {
        await AssertStatusAsync(
            () => throw new UnauthorizedAccessException(),
            StatusCodes.Status401Unauthorized);
        await AssertStatusAsync(
            () => throw new InvalidOperationException("unexpected failure"),
            StatusCodes.Status500InternalServerError,
            "unexpected failure");
    }

    [Fact]
    public async Task HandleEndpointAsync_ReturnsHandlerResult()
    {
        var result = await ApiHandler.HandleEndpointAsync(() => Task.FromResult<IResult>(Results.NoContent()));

        Assert.Equal(StatusCodes.Status204NoContent, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Fact]
    public void HandleResult_ReturnsResultData()
    {
        Assert.Equal("value", ApiHandler.HandleResult(new Result<string>("value")));
    }

    [Fact]
    public void MapErrorResult_MapsNullAndMultipleErrors()
    {
        Assert.Empty(ApiHandler.MapErrorResult((IEnumerable<Error>?)null).Errors ?? []);

        var errors = ApiHandler.MapErrorResult([new Error("one", "first"), new Error("two", "second")]);

        Assert.Equal(2, errors.Errors!.Count);
        Assert.Equal("one", errors.Errors[0].Key);
        Assert.Equal("message", ApiHandler.MapErrorResult("message", "code").Errors![0].Message);
    }

    private static async Task AssertStatusAsync(
        Func<Task<IResult>> handler,
        int expectedStatus,
        string? expectedMessage = null)
    {
        var result = await ApiHandler.HandleEndpointAsync(handler);
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;
        Assert.Equal(expectedStatus, status);

        if (expectedMessage is not null)
        {
            var value = Assert.IsAssignableFrom<IValueHttpResult>(result).Value;
            var body = JsonSerializer.Serialize(value);
            Assert.Contains(expectedMessage, body);
        }
    }
}
