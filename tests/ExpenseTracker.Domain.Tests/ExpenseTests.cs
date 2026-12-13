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

        [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyDescription_Fails(string description)
    {
        var result = Expense.Create(Guid.NewGuid(), description, 100m, ExpenseCategory.Food, Today, Today);

        Assert.False(result.IsSuccess);
        Assert.Contains("Description", result.Error);
    }

    [Fact]
    public void Create_WithDescriptionLongerThan200Chars_Fails()
    {
        var result = Expense.Create(Guid.NewGuid(), new string('a', 201), 100m, ExpenseCategory.Food, Today, Today);

        Assert.False(result.IsSuccess);
        Assert.Contains("Description", result.Error);
    }

    [Fact]
    public void Create_WithFutureDate_Fails()
    {
        var result = Expense.Create(Guid.NewGuid(), "Lunch", 100m, ExpenseCategory.Food, Today.AddDays(1), Today);

        Assert.False(result.IsSuccess);
        Assert.Contains("Date", result.Error);
    }

    [Fact]
    public void Create_WithUndefinedCategory_Fails()
    {
        var result = Expense.Create(Guid.NewGuid(), "Lunch", 100m, (ExpenseCategory)999, Today, Today);

        Assert.False(result.IsSuccess);
        Assert.Contains("Category", result.Error);
    }

    [Fact]
    public void Create_TrimsDescription()
    {
        var result = Expense.Create(Guid.NewGuid(), "  Lunch  ", 100m, ExpenseCategory.Food, Today, Today);

        Assert.Equal("Lunch", result.Value!.Description);
    }

    [Fact]
    public void Update_WithValidData_ChangesFields()
    {
        var expense = Expense.Create(Guid.NewGuid(), "Lunch", 100m, ExpenseCategory.Food, Today, Today).Value!;

        var result = expense.Update("Taxi", 80m, ExpenseCategory.Transport, Today.AddDays(-1), Today);

        Assert.True(result.IsSuccess);
        Assert.Equal("Taxi", expense.Description);
        Assert.Equal(80m, expense.Amount);
        Assert.Equal(ExpenseCategory.Transport, expense.Category);
    }

    [Fact]
    public void Update_WithInvalidData_DoesNotChangeFields()
    {
        var expense = Expense.Create(Guid.NewGuid(), "Lunch", 100m, ExpenseCategory.Food, Today, Today).Value!;

        var result = expense.Update("Taxi", -5m, ExpenseCategory.Transport, Today, Today);

        Assert.False(result.IsSuccess);
        Assert.Equal("Lunch", expense.Description);
        Assert.Equal(100m, expense.Amount);
    }
}