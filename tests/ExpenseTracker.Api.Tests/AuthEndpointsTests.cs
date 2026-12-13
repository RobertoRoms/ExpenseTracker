using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExpenseTracker.Application.Auth;

namespace ExpenseTracker.Api.Tests;

public class AuthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_ThenLogin_ReturnsAccessToken()
    {
        var email = TestClient.UniqueEmail();

        var register = await _client.PostAsJsonAsync("/api/auth/register", new { email, password = TestClient.ValidPassword });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = TestClient.ValidPassword });

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(TestClient.Json);
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
        Assert.Equal(email, auth.User.Email);
    }

    [Fact]
    public async Task Register_WithExistingEmail_Returns409()
    {
        var email = TestClient.UniqueEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new { email, password = TestClient.ValidPassword });

        var response = await _client.PostAsJsonAsync("/api/auth/register", new { email, password = TestClient.ValidPassword });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { email = TestClient.UniqueEmail(), password = "weak" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var email = TestClient.UniqueEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new { email, password = TestClient.ValidPassword });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "WrongPass1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublicEndpoint_WithoutToken_Returns200()
    {
        var response = await _client.GetAsync("/api/auth/public");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithInvalidToken_Returns401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-token");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsTheCurrentUser()
    {
        var client = await TestClient.CreateAuthenticatedAsync(factory);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>(TestClient.Json);
        Assert.NotEqual(Guid.Empty, user!.Id);
    }
}
