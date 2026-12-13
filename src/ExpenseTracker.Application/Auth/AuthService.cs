using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens)
{
    // Same message for unknown email and wrong password, so accounts can't be enumerated.
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<OperationResult<UserDto>> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var passwordError = PasswordPolicy.Validate(request.Password);
        if (passwordError is not null)
            return OperationResult<UserDto>.Failure(ErrorType.Validation, passwordError);

        var email = Normalize(request.Email);
        if (await users.GetByEmailAsync(email, cancellationToken) is not null)
            return OperationResult<UserDto>.Failure(ErrorType.Conflict, "Email is already registered.");

        var created = User.Create(email, hasher.Hash(request.Password));
        if (!created.IsSuccess)
            return OperationResult<UserDto>.Failure(ErrorType.Validation, created.Error);

        await users.AddAsync(created.Value!, cancellationToken);
        return OperationResult<UserDto>.Success(UserDto.FromEntity(created.Value!));
    }

    public async Task<OperationResult<AuthResponse>> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByEmailAsync(Normalize(request.Email), cancellationToken);

        if (user is null || !hasher.Verify(request.Password ?? string.Empty, user.PasswordHash))
            return OperationResult<AuthResponse>.Failure(ErrorType.Unauthorized, InvalidCredentials);

        var token = tokens.Generate(user);
        return OperationResult<AuthResponse>.Success(
            new AuthResponse(token.AccessToken, token.ExpiresAtUtc, UserDto.FromEntity(user)));
    }

    private static string Normalize(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;
}
