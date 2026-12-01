using System.Security.Claims;

namespace ShipNDip.Web.Services;

/// <summary>
/// Identifies whose cart to use: the user id when signed in, otherwise an anonymous id kept in a cookie.
/// </summary>
public interface IBuyerIdProvider
{
    string GetBuyerId();
    string? GetGuestId();
    void ClearGuestId();
}

public sealed class CookieBuyerIdProvider(IHttpContextAccessor accessor) : IBuyerIdProvider
{
    private const string CookieName = "shipndip_cart";

    private HttpContext Context => accessor.HttpContext
        ?? throw new InvalidOperationException("No active HTTP request.");

    public string GetBuyerId()
    {
        var userId = Context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
            return userId;

        var guestId = GetGuestId();
        if (guestId is not null)
            return guestId;

        guestId = $"guest-{Guid.NewGuid():N}";
        Context.Response.Cookies.Append(CookieName, guestId, new CookieOptions
        {
            HttpOnly = true,
            Secure = Context.Request.IsHttps,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
        Context.Items[CookieName] = guestId; // visible to the rest of this request
        return guestId;
    }

    public string? GetGuestId() =>
        Context.Items[CookieName] as string ?? Context.Request.Cookies[CookieName];

    public void ClearGuestId() => Context.Response.Cookies.Delete(CookieName);
}
