using System.Net.Mail;
using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Users;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;

    private User() { }

    public static Result<User> Create(string email, string passwordHash)
    {
        var normalized = email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!IsValidEmail(normalized))
            return Result<User>.Failure("Email is not valid.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            return Result<User>.Failure("Password hash is required.");

        return Result<User>.Success(new User
        {
            Id = Guid.NewGuid(),
            Email = normalized,
            PasswordHash = passwordHash
        });
    }

    // Used only by the data layer to rehydrate persisted records.
    public static User Rehydrate(Guid id, string email, string passwordHash) =>
        new() { Id = id, Email = email, PasswordHash = passwordHash };

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        if (!MailAddress.TryCreate(email, out var address)) return false;
        // Require a dot in the domain part (e.g. "user@domain" is rejected).
        return address.Address == email && address.Host.Contains('.');
    }
}
