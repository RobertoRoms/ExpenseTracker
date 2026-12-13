using ExpenseTracker.Application.Auth;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Users;
using NSubstitute;

namespace ExpenseTracker.Application.Tests.Auth;

public class AuthServiceTests
{
    private const string ValidEmail = "roberto@example.com";
    private const string ValidPassword = "Password123";
    private const string FakeHash = "hashed-password";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(FakeHash);
        _tokens.Generate(Arg.Any<User>())
            .Returns(new AuthToken("jwt-token", new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc)));
        _sut = new AuthService(_users, _hasher, _tokens);
    }

    private static User ExistingUser() => User.Create(ValidEmail, FakeHash).Value!;

    // ---------- Register ----------

    [Fact]
    public async Task RegisterAsync_WithValidData_StoresHashedPasswordAndNormalizedEmail()
    {
        var result = await _sut.RegisterAsync(new RegisterRequest("  Roberto@Example.com ", ValidPassword));

        Assert.True(result.IsSuccess);
        Assert.Equal(ValidEmail, result.Value!.Email);
        _hasher.Received(1).Hash(ValidPassword);
        await _users.Received(1).AddAsync(
            Arg.Is<User>(u => u.Email == ValidEmail && u.PasswordHash == FakeHash),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("Short1")]        // fewer than 8 characters
    [InlineData("OnlyLetters")]   // no digit
    [InlineData("12345678")]      // no letter
    [InlineData("")]
    public async Task RegisterAsync_WithWeakPassword_ReturnsValidationError(string password)
    {
        var result = await _sut.RegisterAsync(new RegisterRequest(ValidEmail, password));

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("Password", result.Error);
        _hasher.DidNotReceive().Hash(Arg.Any<string>());
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidEmail_ReturnsValidationError()
    {
        var result = await _sut.RegisterAsync(new RegisterRequest("not-an-email", ValidPassword));

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ReturnsConflict()
    {
        _users.GetByEmailAsync(ValidEmail, Arg.Any<CancellationToken>()).Returns(ExistingUser());

        var result = await _sut.RegisterAsync(new RegisterRequest("ROBERTO@example.com", ValidPassword));

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    // ---------- Login ----------

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsToken()
    {
        var user = ExistingUser();
        _users.GetByEmailAsync(ValidEmail, Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(ValidPassword, FakeHash).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest(" Roberto@Example.com", ValidPassword));

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt-token", result.Value!.AccessToken);
        Assert.Equal(ValidEmail, result.Value.User.Email);
        _tokens.Received(1).Generate(user);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsUnauthorized()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var result = await _sut.LoginAsync(new LoginRequest(ValidEmail, ValidPassword));

        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
        _tokens.DidNotReceive().Generate(Arg.Any<User>());
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsSameErrorAsUnknownEmail()
    {
        _users.GetByEmailAsync(ValidEmail, Arg.Any<CancellationToken>()).Returns(ExistingUser());
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        var unknownEmail = await _sut.LoginAsync(new LoginRequest("other@example.com", ValidPassword));

        var wrongPassword = await _sut.LoginAsync(new LoginRequest(ValidEmail, "WrongPass1"));

        Assert.Equal(ErrorType.Unauthorized, wrongPassword.ErrorType);
        Assert.Equal(unknownEmail.Error, wrongPassword.Error);
        _tokens.DidNotReceive().Generate(Arg.Any<User>());
    }
}
