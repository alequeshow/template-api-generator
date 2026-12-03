using Template.Security;

namespace Template.Security.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void HashPassword_ProducesSaltedHashThatVerifiesOriginalPassword()
    {
        var hash = _hasher.HashPassword("correct horse battery staple");

        Assert.Equal(48, Convert.FromBase64String(hash).Length);
        Assert.True(_hasher.VerifyPassword("correct horse battery staple", hash));
        Assert.False(_hasher.VerifyPassword("wrong password", hash));
    }

    [Fact]
    public void HashPassword_RecognizesAlreadyHashedValue()
    {
        var hash = _hasher.HashPassword("password");

        Assert.Equal(hash, _hasher.HashPassword(hash));
    }

    [Fact]
    public void VerifyPassword_MalformedValue_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => _hasher.VerifyPassword("password", "not-base64"));
    }
}
