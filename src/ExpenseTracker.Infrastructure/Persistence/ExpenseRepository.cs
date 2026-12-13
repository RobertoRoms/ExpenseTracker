using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Domain.Expenses;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>ADO.NET implementation of <see cref="IExpenseRepository"/> using parameterized SQL.</summary>
public sealed class ExpenseRepository(SqliteConnectionFactory connectionFactory) : IExpenseRepository
{
    private const string SelectColumns = "SELECT Id, UserId, Description, Amount, Category, Date FROM Expenses";

    public async Task AddAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Expenses (Id, UserId, Description, Amount, Category, Date)
            VALUES ($id, $userId, $description, $amount, $category, $date);
            """;
        AddParameters(command, expense);
        command.Parameters.AddWithValue("$userId", SqliteMapping.ToDb(expense.UserId));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"{SelectColumns} WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteMapping.ToDb(id));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<Expense>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"{SelectColumns} WHERE UserId = $userId ORDER BY Date DESC, rowid DESC;";
        command.Parameters.AddWithValue("$userId", SqliteMapping.ToDb(userId));

        var expenses = new List<Expense>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            expenses.Add(Map(reader));

        return expenses;
    }

    public async Task UpdateAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Expenses
            SET Description = $description, Amount = $amount, Category = $category, Date = $date
            WHERE Id = $id;
            """;
        AddParameters(command, expense);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Expenses WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteMapping.ToDb(id));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddParameters(SqliteCommand command, Expense expense)
    {
        command.Parameters.AddWithValue("$id", SqliteMapping.ToDb(expense.Id));
        command.Parameters.AddWithValue("$description", expense.Description);
        command.Parameters.AddWithValue("$amount", SqliteMapping.ToDb(expense.Amount));
        command.Parameters.AddWithValue("$category", expense.Category.ToString());
        command.Parameters.AddWithValue("$date", SqliteMapping.ToDb(expense.Date));
    }

    private static Expense Map(SqliteDataReader reader) =>
        Expense.Rehydrate(
            SqliteMapping.ToGuid(reader.GetString(0)),
            SqliteMapping.ToGuid(reader.GetString(1)),
            reader.GetString(2),
            SqliteMapping.ToDecimal(reader.GetString(3)),
            Enum.Parse<ExpenseCategory>(reader.GetString(4)),
            SqliteMapping.ToDateOnly(reader.GetString(5)));
}
