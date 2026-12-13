using ExpenseTracker.Application.Auth;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>ADO.NET implementation of <see cref="IUserRepository"/> using parameterized SQL.</summary>
public sealed class UserRepository(SqliteConnectionFactory connectionFactory) : IUserRepository
{
    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Users (Id, Email, PasswordHash)
            VALUES ($id, $email, $passwordHash);
            """;
        command.Parameters.AddWithValue("$id", SqliteMapping.ToDb(user.Id));
        command.Parameters.AddWithValue("$email", user.Email);
        command.Parameters.AddWithValue("$passwordHash", user.PasswordHash);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Email, PasswordHash FROM Users WHERE Email = $email;";
        command.Parameters.AddWithValue("$email", normalizedEmail);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return User.Rehydrate(
            SqliteMapping.ToGuid(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2));
    }
}
