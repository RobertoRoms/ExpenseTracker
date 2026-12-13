using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Auth;

public interface ITokenService
{
    AuthToken Generate(User user);
}

public sealed record AuthToken(string AccessToken, DateTime ExpiresAtUtc);
