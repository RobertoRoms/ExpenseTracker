using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Expenses;

namespace ExpenseTracker.Api.Tests;

public class ExpensesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Yesterday avoids any time-zone edge case with the "date cannot be in the future" rule.
    private static readonly string Yesterday = DateOnly.FromDateTime(DateTime.Now).AddDays(-1).ToString("yyyy-MM-dd");

    private static object NewExpense(string description = "Lunch", decimal amount = 150.50m) =>
        new { description, amount, category = "Food", date = Yesterday };

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/expenses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FullCrudFlow_WorksForTheOwner()
    {
        var client = await TestClient.CreateAuthenticatedAsync(factory);

        // Create
        var create = await client.PostAsJsonAsync("/api/expenses", NewExpense());
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);
        var created = await create.Content.ReadFromJsonAsync<ExpenseDto>(TestClient.Json);

        // Read one
        var get = await client.GetAsync($"/api/expenses/{created!.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        // List
        var list = await client.GetFromJsonAsync<List<ExpenseDto>>("/api/expenses", TestClient.Json);
        Assert.Contains(list!, e => e.Id == created.Id);

        // Update
        var update = await client.PutAsJsonAsync($"/api/expenses/{created.Id}",
            new { description = "Taxi", amount = 80m, category = "Transport", date = Yesterday });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<ExpenseDto>(TestClient.Json);
        Assert.Equal("Taxi", updated!.Description);

        // Delete
        var delete = await client.DeleteAsync($"/api/expenses/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/expenses/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Create_WithInvalidAmount_Returns400WithProblemDetails()
    {
        var client = await TestClient.CreateAuthenticatedAsync(factory);

        var response = await client.PostAsJsonAsync("/api/expenses", NewExpense(amount: -5m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_WithUnknownCategory_Returns400()
    {
        var client = await TestClient.CreateAuthenticatedAsync(factory);

        var response = await client.PostAsJsonAsync("/api/expenses",
            new { description = "Lunch", amount = 10m, category = "NotACategory", date = Yesterday });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnotherUser_CannotReadUpdateOrDeleteMyExpense()
    {
        var owner = await TestClient.CreateAuthenticatedAsync(factory);
        var intruder = await TestClient.CreateAuthenticatedAsync(factory);
        var create = await owner.PostAsJsonAsync("/api/expenses", NewExpense());
        var expense = await create.Content.ReadFromJsonAsync<ExpenseDto>(TestClient.Json);
        var url = $"/api/expenses/{expense!.Id}";

        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.PutAsJsonAsync(url, NewExpense("Hacked"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(url)).StatusCode);
    }
}
