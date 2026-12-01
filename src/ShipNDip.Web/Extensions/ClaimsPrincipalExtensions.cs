using System.Security.Claims;
using ShipNDip.Domain.Constants;
using ShipNDip.Infrastructure.Identity;

namespace ShipNDip.Web.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The current user is not signed in.");

    public static string GetEmail(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Email) ?? user.Identity?.Name ?? string.Empty;

    public static string GetFullName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ApplicationClaimsPrincipalFactory.FullNameClaim) ?? user.Identity?.Name ?? "Customer";

    public static string GetFirstName(this ClaimsPrincipal user) =>
        user.GetFullName().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
}
