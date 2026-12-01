using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ShipNDip.Application.Common;
using ShipNDip.Application.Features.Users;
using ShipNDip.Domain.Constants;

namespace ShipNDip.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<Result<string>> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            FullName = dto.FullName.Trim()
        };

        var created = await userManager.CreateAsync(user, dto.Password);
        if (!created.Succeeded)
            return Result<string>.Failure(Describe(created));

        await userManager.AddToRoleAsync(user, Roles.Customer);
        await signInManager.SignInAsync(user, isPersistent: false);

        logger.LogInformation("New customer registered: {UserId}", user.Id);
        return Result<string>.Success(user.Id);
    }

    public async Task<Result<string>> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        const string invalid = "Invalid email or password.";

        var user = await userManager.FindByEmailAsync(dto.Email.Trim());
        if (user is null)
            return Result<string>.Failure(invalid);

        var result = await signInManager.PasswordSignInAsync(user, dto.Password, dto.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            logger.LogWarning("Locked-out account {UserId} tried to sign in", user.Id);
            return Result<string>.Failure("This account is locked. Please try again later or contact support.");
        }

        return result.Succeeded ? Result<string>.Success(user.Id) : Result<string>.Failure(invalid);
    }

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public async Task<ProfileDto?> GetProfileAsync(string userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null ? null : new ProfileDto(user.FullName, user.Email ?? string.Empty, user.PhoneNumber);
    }

    public async Task<Result> UpdateProfileAsync(string userId, UpdateProfileDto dto, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        user.FullName = dto.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
            return Result.Failure(Describe(updated));

        await signInManager.RefreshSignInAsync(user); // refresh the cookie so the new name shows immediately
        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword,
        CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        var changed = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changed.Succeeded)
            return Result.Failure(Describe(changed));

        await signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    private static string Describe(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));
}
