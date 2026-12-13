using ExpenseTracker.Infrastructure.Security;

namespace ExpenseTracker.Infrastructure.Tests.Security;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _sut = new();

    [Fact]
    public void Verify_WithTheSamePassword_ReturnsTrue()
    {
        var hash = _sut.Hash("Password123");

        Assert.True(_sut.Verify("Password123", hash));
    }

    [Fact]
    public void Verify_WithAWrongPassword_ReturnsFalse()
    {
        var hash = _sut.Hash("Password123");

        Assert.False(_sut.Verify("Password124", hash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashesBecauseOfRandomSalt()
    {
        Assert.NotEqual(_sut.Hash("Password123"), _sut.Hash("Password123"));
    }

    [Fact]
    public void Hash_NeverContainsThePlainPassword()
    {
        Assert.DoesNotContain("Password123", _sut.Hash("Password123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("PBKDF2-SHA256$abc$!!!$???")]
    public void Verify_WithAMalformedHash_ReturnsFalse(string malformedHash)
    {
        Assert.False(_sut.Verify("Password123", malformedHash));
    }
}
