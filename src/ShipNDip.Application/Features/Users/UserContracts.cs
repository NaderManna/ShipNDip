using ShipNDip.Application.Common;

namespace ShipNDip.Application.Features.Users;

public sealed record RegisterDto(string FullName, string Email, string Password);

public sealed record LoginDto(string Email, string Password, bool RememberMe);

public sealed record ProfileDto(string FullName, string Email, string? PhoneNumber);

public sealed record UpdateProfileDto(string FullName, string? PhoneNumber);

public sealed record UserDto(
    string Id,
    string FullName,
    string Email,
    bool IsAdmin,
    bool IsLockedOut,
    DateTime CreatedAtUtc);

/// <summary>
/// Sign-in, registration and profile operations. Defined here, implemented with
/// ASP.NET Core Identity in the Infrastructure layer, so controllers never touch Identity directly.
/// </summary>
public interface IAuthService
{
    /// <summary>Creates a Customer account and signs the user in. Returns the new user id.</summary>
    Task<Result<string>> RegisterAsync(RegisterDto dto, CancellationToken ct = default);

    /// <summary>Signs the user in. Returns the user id on success.</summary>
    Task<Result<string>> LoginAsync(LoginDto dto, CancellationToken ct = default);

    Task LogoutAsync();
    Task<ProfileDto?> GetProfileAsync(string userId, CancellationToken ct = default);
    Task<Result> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken ct = default);
    Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken ct = default);
}

/// <summary>Admin user management.</summary>
public interface IUserService
{
    Task<PagedResult<UserDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<Result> SetAdminAsync(string userId, bool makeAdmin, string actingUserId, CancellationToken ct = default);
    Task<Result> SetLockedAsync(string userId, bool locked, string actingUserId, CancellationToken ct = default);
    Task<int> CountCustomersAsync(CancellationToken ct = default);
}
