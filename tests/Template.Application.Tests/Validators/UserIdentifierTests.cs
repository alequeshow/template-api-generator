using Template.Model.ValueObjects;

namespace Template.Application.Tests.Validators;

public class UserIdentifierTests
{
    [Theory]
    [InlineData("A")]
    [InlineData("Ada123")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("Ada.Lovelace@Example.com")]
    [InlineData("user+tag@example.com")]
    public void IsValid_AcceptsSupportedIdentifiers(string value)
    {
        var userId = new UserIdentifier(value);

        Assert.True(UserIdentifier.IsValid(userId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad user")]
    [InlineData("bad/user")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("not-an-email")]
    public void IsValid_RejectsUnsupportedIdentifiers(string value)
    {
        var userId = new UserIdentifier(value);

        Assert.False(UserIdentifier.IsValid(userId));
    }

    [Fact]
    public void IsValid_AcceptsEmailAt254CharacterBoundary()
    {
        var value = $"{new string('a', 64)}@{new string('b', 63)}.{new string('c', 63)}.{new string('d', 61)}";

        Assert.Equal(254, value.Length);
        Assert.True(UserIdentifier.IsValid(new UserIdentifier(value)));
    }

    [Fact]
    public void IsValid_RejectsEmailOver254CharacterBoundary()
    {
        var value = $"{new string('a', 64)}@{new string('b', 63)}.{new string('c', 63)}.{new string('d', 62)}";

        Assert.Equal(255, value.Length);
        Assert.False(UserIdentifier.IsValid(new UserIdentifier(value)));
    }

    [Fact]
    public void IsValid_NormalizesIdentifierToLowercase()
    {
        var userId = new UserIdentifier("Ada.Lovelace@Example.COM");

        Assert.Equal("ada.lovelace@example.com", userId.Identifier);
    }
}
