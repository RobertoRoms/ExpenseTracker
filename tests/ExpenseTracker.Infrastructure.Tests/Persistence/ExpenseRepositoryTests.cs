using ExpenseTracker.Domain.Expenses;
using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Persistence;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

public class ExpenseRepositoryTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    private readonly SqliteTestDatabase _db = new();
    private readonly ExpenseRepository _sut;
    private readonly UserRepository _users;

    public ExpenseRepositoryTests()
    {
        _sut = new ExpenseRepository(_db.Factory);
        _users = new UserRepository(_db.Factory);
    }

    public void Dispose() => _db.Dispose();

    private async Task<Guid> CreateUserAsync(string email = "roberto@example.com")
    {
        var user = User.Create(email, "hash").Value!;
        await _users.AddAsync(user);
        return user.Id;
    }

    private static Expense NewExpense(Guid userId, string description = "Lunch", decimal amount = 150.50m, DateOnly? date = null) =>
        Expense.Create(userId, description, amount, ExpenseCategory.Food, date ?? Today, Today).Value!;

    [Fact]
    public async Task AddAsync_ThenGetById_RoundTripsAllFields()
    {
        var userId = await CreateUserAsync();
        var expense = NewExpense(userId, amount: 1234.56m);

        await _sut.AddAsync(expense);
        var loaded = await _sut.GetByIdAsync(expense.Id);

        Assert.NotNull(loaded);
        Assert.Equal(expense.Id, loaded.Id);
        Assert.Equal(userId, loaded.UserId);
        Assert.Equal("Lunch", loaded.Description);
        Assert.Equal(1234.56m, loaded.Amount);
        Assert.Equal(ExpenseCategory.Food, loaded.Category);
        Assert.Equal(Today, loaded.Date);
    }

    [Fact]
    public async Task GetByIdAsync_WhenExpenseDoesNotExist_ReturnsNull()
    {
        var loaded = await _sut.GetByIdAsync(Guid.NewGuid());

        Assert.Null(loaded);
    }

    [Fact]
    public async Task ListByUserAsync_ReturnsOnlyThatUsersExpenses_NewestFirst()
    {
        var userId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync("other@example.com");
        await _sut.AddAsync(NewExpense(userId, "Older", date: Today.AddDays(-5)));
        await _sut.AddAsync(NewExpense(userId, "Newer", date: Today));
        await _sut.AddAsync(NewExpense(otherUserId, "Not mine"));

        var list = await _sut.ListByUserAsync(userId);

        Assert.Equal(2, list.Count);
        Assert.Equal("Newer", list[0].Description);
        Assert.Equal("Older", list[1].Description);
    }

    [Fact]
    public async Task UpdateAsync_PersistsChanges()
    {
        var userId = await CreateUserAsync();
        var expense = NewExpense(userId);
        await _sut.AddAsync(expense);

        expense.Update("Taxi", 80m, ExpenseCategory.Transport, Today.AddDays(-1), Today);
        await _sut.UpdateAsync(expense);
        var loaded = await _sut.GetByIdAsync(expense.Id);

        Assert.Equal("Taxi", loaded!.Description);
        Assert.Equal(80m, loaded.Amount);
        Assert.Equal(ExpenseCategory.Transport, loaded.Category);
        Assert.Equal(Today.AddDays(-1), loaded.Date);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheExpense()
    {
        var userId = await CreateUserAsync();
        var expense = NewExpense(userId);
        await _sut.AddAsync(expense);

        await _sut.DeleteAsync(expense.Id);

        Assert.Null(await _sut.GetByIdAsync(expense.Id));
    }
}
