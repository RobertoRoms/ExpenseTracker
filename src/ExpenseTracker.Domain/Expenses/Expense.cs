using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Expenses;

public sealed class Expense
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public ExpenseCategory Category { get; private set; }
    public DateOnly Date { get; private set; }

    private Expense() { }

    public static Result<Expense> Create(
        Guid userId, string description, decimal amount,
        ExpenseCategory category, DateOnly date, DateOnly today)
    {
        if (amount <= 0)
            return Result<Expense>.Failure("Amount must be greater than zero.");

        return Result<Expense>.Success(new Expense
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Description = description,
            Amount = amount,
            Category = category,
            Date = date
        });
    }
}