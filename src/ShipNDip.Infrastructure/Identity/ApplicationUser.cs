using Microsoft.AspNetCore.Identity;

namespace ShipNDip.Infrastructure.Identity;

/// <summary>The store's user account, extending the standard Identity user.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
