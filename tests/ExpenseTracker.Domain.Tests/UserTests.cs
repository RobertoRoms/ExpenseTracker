using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Domain.Tests;

public class UserTests
{
    private const string Hash = "hashed-password";

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    [InlineData("missing@domain")]
    public void Create_WithInvalidEmail_Fails(string email)
    {
        var result = User.Create(email, Hash);

        Assert.False(result.IsSuccess);
        Assert.Contains("Email", result.Error);
    }

    [Fact]
    public void Create_NormalizesEmailToLowercaseAndTrims()
    {
        var result = User.Create("  Roberto@Example.COM ", Hash);

        Assert.True(result.IsSuccess);
        Assert.Equal("roberto@example.com", result.Value!.Email);
    }

    [Fact]
    public void Create_WithEmptyPasswordHash_Fails()
    {
        var result = User.Create("roberto@example.com", "");

        Assert.False(result.IsSuccess);
        Assert.Contains("Password", result.Error);
    }

    [Fact]
    public void Create_WithValidData_AssignsIdAndHash()
    {
        var result = User.Create("roberto@example.com", Hash);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value!.Id);
        Assert.Equal(Hash, result.Value.PasswordHash);
    }
}
