using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Expenses;

public sealed record ExpenseDto(Guid Id, string Description, decimal Amount, ExpenseCategory Category, DateOnly Date)
{
    public static ExpenseDto FromEntity(Expense expense) =>
        new(expense.Id, expense.Description, expense.Amount, expense.Category, expense.Date);
}
