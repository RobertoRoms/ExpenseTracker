using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExpenseTracker.Application.Auth;

namespace ExpenseTracker.Api.Tests;

internal static class TestClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public const string ValidPassword = "Password123";

    public static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    /// <summary>Registers a brand-new user, logs in and returns a client carrying its bearer token.</summary>
    public static async Task<HttpClient> CreateAuthenticatedAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();

        (await client.PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword }))
            .EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = ValidPassword });
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(Json);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }
}
