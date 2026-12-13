using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Auth;

public sealed record RegisterRequest(string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email)
{
    public static UserDto FromEntity(User user) => new(user.Id, user.Email);
}

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
