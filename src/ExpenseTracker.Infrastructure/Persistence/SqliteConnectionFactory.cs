using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>Creates and opens ADO.NET connections to the SQLite database.</summary>
public sealed class SqliteConnectionFactory(string connectionString)
{
    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
