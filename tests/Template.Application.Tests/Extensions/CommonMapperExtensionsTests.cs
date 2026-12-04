using Template.Application.Extensions;
using Template.Model.ValueObjects;

namespace Template.Application.Tests.Extensions;

public class CommonMapperExtensionsTests
{
    [Fact]
    public void ToErrorsContract_MapsErrorKeysAndMessages()
    {
        var result = new[] { new Error("Invalid", "invalid value") }.ToErrorsContract();

        Assert.NotNull(result);
        Assert.Equal("Invalid", result[0].Key);
        Assert.Equal("invalid value", result[0].Message);
    }

    [Fact]
    public void ToErrorsContract_NullSource_ReturnsNull()
    {
        Assert.Null(CommonMapperExtensions.ToErrorsContract(null!));
    }
}
