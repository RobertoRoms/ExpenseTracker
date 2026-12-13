using ExpenseTracker.Application.Common;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Domain.Expenses;
using NSubstitute;

namespace ExpenseTracker.Application.Tests.Expenses;

public class ExpenseServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IExpenseRepository _repository = Substitute.For<IExpenseRepository>();
    private readonly ExpenseService _sut;

    public ExpenseServiceTests()
    {
        var clock = Substitute.For<IClock>();
        clock.Today.Returns(Today);
        _sut = new ExpenseService(_repository, clock);
    }

    private static ExpenseRequest ValidRequest() =>
        new("Lunch", 150m, ExpenseCategory.Food, Today);

    private Expense ExistingExpense(Guid ownerId) =>
        Expense.Create(ownerId, "Lunch", 150m, ExpenseCategory.Food, Today, Today).Value!;

    // ---------- Create ----------

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsAndReturnsDto()
    {
        var result = await _sut.CreateAsync(_userId, ValidRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal("Lunch", result.Value!.Description);
        await _repository.Received(1).AddAsync(
            Arg.Is<Expense>(e => e.UserId == _userId && e.Amount == 150m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ReturnsValidationErrorAndDoesNotPersist()
    {
        var request = ValidRequest() with { Amount = -1m };

        var result = await _sut.CreateAsync(_userId, request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _repository.DidNotReceive().AddAsync(Arg.Any<Expense>(), Arg.Any<CancellationToken>());
    }

    // ---------- Get ----------

    [Fact]
    public async Task GetAsync_WhenExpenseBelongsToUser_ReturnsDto()
    {
        var expense = ExistingExpense(_userId);
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);

        var result = await _sut.GetAsync(_userId, expense.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(expense.Id, result.Value!.Id);
    }

    [Fact]
    public async Task GetAsync_WhenExpenseDoesNotExist_ReturnsNotFound()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Expense?)null);

        var result = await _sut.GetAsync(_userId, Guid.NewGuid());

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task GetAsync_WhenExpenseBelongsToAnotherUser_ReturnsNotFound()
    {
        var expense = ExistingExpense(Guid.NewGuid());
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);

        var result = await _sut.GetAsync(_userId, expense.Id);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // ---------- List ----------

    [Fact]
    public async Task ListAsync_ReturnsOnlyTheUsersExpenses()
    {
        var expenses = new List<Expense> { ExistingExpense(_userId), ExistingExpense(_userId) };
        _repository.ListByUserAsync(_userId, Arg.Any<CancellationToken>()).Returns(expenses);

        var result = await _sut.ListAsync(_userId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        await _repository.Received(1).ListByUserAsync(_userId, Arg.Any<CancellationToken>());
    }

    // ---------- Update ----------

    [Fact]
    public async Task UpdateAsync_WithValidRequest_PersistsChanges()
    {
        var expense = ExistingExpense(_userId);
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);
        var request = new ExpenseRequest("Taxi", 80m, ExpenseCategory.Transport, Today);

        var result = await _sut.UpdateAsync(_userId, expense.Id, request);

        Assert.True(result.IsSuccess);
        Assert.Equal("Taxi", result.Value!.Description);
        await _repository.Received(1).UpdateAsync(expense, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidRequest_ReturnsValidationErrorAndDoesNotPersist()
    {
        var expense = ExistingExpense(_userId);
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);
        var request = ValidRequest() with { Description = "" };

        var result = await _sut.UpdateAsync(_userId, expense.Id, request);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Expense>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenExpenseBelongsToAnotherUser_ReturnsNotFound()
    {
        var expense = ExistingExpense(Guid.NewGuid());
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);

        var result = await _sut.UpdateAsync(_userId, expense.Id, ValidRequest());

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Expense>(), Arg.Any<CancellationToken>());
    }

    // ---------- Delete ----------

    [Fact]
    public async Task DeleteAsync_WhenExpenseBelongsToUser_Deletes()
    {
        var expense = ExistingExpense(_userId);
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);

        var result = await _sut.DeleteAsync(_userId, expense.Id);

        Assert.True(result.IsSuccess);
        await _repository.Received(1).DeleteAsync(expense.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenExpenseBelongsToAnotherUser_ReturnsNotFoundAndDoesNotDelete()
    {
        var expense = ExistingExpense(Guid.NewGuid());
        _repository.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);

        var result = await _sut.DeleteAsync(_userId, expense.Id);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
