using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Domain.Tests;

public class ExpenseTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Create_WithNonPositiveAmount_Fails(decimal amount)
    {
        var result = Expense.Create(Guid.NewGuid(), "Lunch", amount, ExpenseCategory.Food, Today, Today);

        Assert.False(result.IsSuccess);
        Assert.Contains("Amount", result.Error);
    }

    [Fact]
    public void Create_WithValidData_Succeeds()
    {
        var userId = Guid.NewGuid();

        var result = Expense.Create(userId, "Lunch", 150.50m, ExpenseCategory.Food, Today, Today);

        Assert.True(result.IsSuccess);
        Assert.Equal(150.50m, result.Value!.Amount);
        Assert.Equal(userId, result.Value.UserId);
    }
}