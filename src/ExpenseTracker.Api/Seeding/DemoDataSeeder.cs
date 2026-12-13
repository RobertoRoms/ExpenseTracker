using ExpenseTracker.Application.Auth;
using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Domain.Expenses;
using ExpenseTracker.Domain.Users;

namespace ExpenseTracker.Api.Seeding;

/// <summary>Creates a demo account with sample expenses the first time the app starts. Idempotent.</summary>
public sealed class DemoDataSeeder(
    IUserRepository users,
    IExpenseRepository expenses,
    IPasswordHasher hasher,
    IClock clock,
    ILogger<DemoDataSeeder> logger)
{
    public const string DemoEmail = "demo@expensetracker.dev";
    public const string DemoPassword = "Demo1234";

    private static readonly (string Description, decimal Amount, ExpenseCategory Category, int DaysAgo)[] SampleExpenses =
    [
        ("Weekly groceries", 1250.40m, ExpenseCategory.Food, 1),
        ("Ride to the office", 185.00m, ExpenseCategory.Transport, 2),
        ("Monthly rent", 12000.00m, ExpenseCategory.Housing, 5),
        ("Cinema tickets", 320.00m, ExpenseCategory.Entertainment, 7),
        ("Pharmacy", 450.75m, ExpenseCategory.Health, 10),
        ("Coffee with the team", 210.00m, ExpenseCategory.Food, 12)
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await users.GetByEmailAsync(DemoEmail, cancellationToken) is not null)
            return;

        var user = User.Create(DemoEmail, hasher.Hash(DemoPassword)).Value!;
        await users.AddAsync(user, cancellationToken);

        var today = clock.Today;
        foreach (var (description, amount, category, daysAgo) in SampleExpenses)
        {
            var expense = Expense.Create(user.Id, description, amount, category, today.AddDays(-daysAgo), today).Value!;
            await expenses.AddAsync(expense, cancellationToken);
        }

        logger.LogInformation("Seeded demo user {Email} with {Count} expenses.", DemoEmail, SampleExpenses.Length);
    }
}
