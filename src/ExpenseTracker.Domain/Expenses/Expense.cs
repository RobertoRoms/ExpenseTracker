using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Expenses;

public sealed class Expense
{
    public const int DescriptionMaxLength = 200;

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
        var error = Validate(description, amount, category, date, today);
        if (error is not null)
            return Result<Expense>.Failure(error);

        return Result<Expense>.Success(new Expense
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Description = description.Trim(),
            Amount = amount,
            Category = category,
            Date = date
        });
    }

    public Result<Expense> Update(
        string description, decimal amount,
        ExpenseCategory category, DateOnly date, DateOnly today)
    {
        var error = Validate(description, amount, category, date, today);
        if (error is not null)
            return Result<Expense>.Failure(error);

        Description = description.Trim();
        Amount = amount;
        Category = category;
        Date = date;
        return Result<Expense>.Success(this);
    }

    // Used only by the data layer to rehydrate persisted records.
    public static Expense Rehydrate(
        Guid id, Guid userId, string description, decimal amount,
        ExpenseCategory category, DateOnly date) => new()
    {
        Id = id, UserId = userId, Description = description,
        Amount = amount, Category = category, Date = date
    };

    private static string? Validate(
        string description, decimal amount,
        ExpenseCategory category, DateOnly date, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(description))
            return "Description is required.";
        if (description.Trim().Length > DescriptionMaxLength)
            return $"Description must be at most {DescriptionMaxLength} characters.";
        if (amount <= 0)
            return "Amount must be greater than zero.";
        if (!Enum.IsDefined(category))
            return "Category is not valid.";
        if (date > today)
            return "Date cannot be in the future.";
        return null;
    }
}