using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Application.Auth;

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>Looks up a user by an already normalized (trimmed, lower-cased) email.</summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}
