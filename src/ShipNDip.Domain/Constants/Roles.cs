namespace ShipNDip.Domain.Constants;

/// <summary>
/// The two security roles used across the application.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = [Admin, Customer];
}
