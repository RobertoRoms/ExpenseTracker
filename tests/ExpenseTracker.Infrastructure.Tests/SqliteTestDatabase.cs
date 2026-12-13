using ExpenseTracker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Infrastructure.Tests;

/// <summary>
/// Isolated, real SQLite database that lives in memory for the duration of a test.
/// A "keep-alive" connection stays open because a shared in-memory database is
/// destroyed as soon as its last connection closes.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _keepAlive;

    public SqliteConnectionFactory Factory { get; }

    public SqliteTestDatabase()
    {
        var connectionString =
            $"Data Source=test-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True";

        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();

        Factory = new SqliteConnectionFactory(connectionString);
        new DatabaseInitializer(Factory).InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _keepAlive.Dispose();
}
