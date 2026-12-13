using ExpenseTracker.Domain.Users;
using ExpenseTracker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Infrastructure.Tests.Persistence;

public class UserRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly UserRepository _sut;

    public UserRepositoryTests() => _sut = new UserRepository(_db.Factory);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task AddAsync_ThenGetByEmail_ReturnsSameUser()
    {
        var user = User.Create("roberto@example.com", "hash").Value!;

        await _sut.AddAsync(user);
        var loaded = await _sut.GetByEmailAsync("roberto@example.com");

        Assert.NotNull(loaded);
        Assert.Equal(user.Id, loaded.Id);
        Assert.Equal(user.Email, loaded.Email);
        Assert.Equal(user.PasswordHash, loaded.PasswordHash);
    }

    [Fact]
    public async Task GetByEmailAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        var loaded = await _sut.GetByEmailAsync("nobody@example.com");

        Assert.Null(loaded);
    }

    [Fact]
    public async Task AddAsync_WithDuplicateEmail_IsRejectedByTheDatabase()
    {
        await _sut.AddAsync(User.Create("roberto@example.com", "hash").Value!);

        await Assert.ThrowsAsync<SqliteException>(
            () => _sut.AddAsync(User.Create("roberto@example.com", "other-hash").Value!));
    }
}
