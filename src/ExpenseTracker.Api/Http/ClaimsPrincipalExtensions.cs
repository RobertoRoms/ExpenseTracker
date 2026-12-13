using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ExpenseTracker.Api.Http;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? throw new InvalidOperationException("The token has no 'sub' claim."));

    public static string GetEmail(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty;
}
