using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Expenses;

public sealed record ExpenseRequest(string Description, decimal Amount, ExpenseCategory Category, DateOnly Date);
