using ExpenseTracker.Api.Seeding;
using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Api.Configuration;

public static class DatabaseStartup
{
    /// <summary>Creates the schema and, unless disabled with <c>Seed:Enabled=false</c>, seeds demo data.</summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();

        if (app.Configuration.GetValue("Seed:Enabled", defaultValue: true))
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }
}
