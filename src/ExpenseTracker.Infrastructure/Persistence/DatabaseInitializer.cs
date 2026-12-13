namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>Creates the schema if it does not exist yet. Idempotent, safe to run on every startup.</summary>
public sealed class DatabaseInitializer(SqliteConnectionFactory connectionFactory)
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Users (
            Id           TEXT NOT NULL PRIMARY KEY,
            Email        TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Expenses (
            Id          TEXT NOT NULL PRIMARY KEY,
            UserId      TEXT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
            Description TEXT NOT NULL,
            Amount      TEXT NOT NULL,
            Category    TEXT NOT NULL,
            Date        TEXT NOT NULL
        );

        CREATE INDEX IF NOT EXISTS IX_Expenses_UserId_Date ON Expenses (UserId, Date DESC);
        """;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = Schema;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
