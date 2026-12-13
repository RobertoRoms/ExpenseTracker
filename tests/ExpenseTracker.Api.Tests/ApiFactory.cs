using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ExpenseTracker.Api.Tests;

/// <summary>
/// Boots the real API in memory against an isolated in-memory SQLite database,
/// with demo-data seeding turned off so every test controls its own data.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=api-test-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True";

    private readonly SqliteConnection _keepAlive;

    public ApiFactory()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _connectionString,
                ["Jwt:Issuer"] = "ExpenseTracker.Tests",
                ["Jwt:Audience"] = "ExpenseTracker.Tests.Client",
                ["Jwt:SigningKey"] = "integration-test-signing-key-at-least-32-bytes!",
                ["Jwt:ExpirationMinutes"] = "30",
                ["Seed:Enabled"] = "false"
            }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _keepAlive.Dispose();
    }
}
