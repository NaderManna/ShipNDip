using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipNDip.Application.Common;
using ShipNDip.Application.Features.Users;
using ShipNDip.Domain.Constants;

namespace ShipNDip.Infrastructure.Identity;

public sealed class UserService(UserManager<ApplicationUser> userManager, ILogger<UserService> logger) : IUserService
{
    public async Task<PagedResult<UserDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var query = userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email!.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var adminIds = (await userManager.GetUsersInRoleAsync(Roles.Admin)).Select(u => u.Id).ToHashSet();
        var now = DateTimeOffset.UtcNow;

        var items = users
            .Select(u => new UserDto(u.Id, u.FullName, u.Email ?? string.Empty, adminIds.Contains(u.Id),
                u.LockoutEnd.HasValue && u.LockoutEnd > now, u.CreatedAtUtc))
            .ToList();

        return new PagedResult<UserDto>(items, total, page, pageSize);
    }

    public async Task<Result> SetAdminAsync(string userId, bool makeAdmin, string actingUserId, CancellationToken ct = default)
    {
        if (userId == actingUserId && !makeAdmin)
            return Result.Failure("You cannot remove your own admin role.");

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);
        if (isAdmin == makeAdmin)
            return Result.Success();

        var result = makeAdmin
            ? await userManager.AddToRoleAsync(user, Roles.Admin)
            : await userManager.RemoveFromRoleAsync(user, Roles.Admin);
        if (!result.Succeeded)
            return Result.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));

        await userManager.UpdateSecurityStampAsync(user); // forces the user's cookie to refresh its roles
        logger.LogInformation("User {UserId} admin role set to {IsAdmin} by {ActingUserId}", userId, makeAdmin, actingUserId);
        return Result.Success();
    }

    public async Task<Result> SetLockedAsync(string userId, bool locked, string actingUserId, CancellationToken ct = default)
    {
        if (userId == actingUserId)
            return Result.Failure("You cannot lock your own account.");

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.MaxValue : null);
        await userManager.UpdateSecurityStampAsync(user); // signs a locked user out everywhere

        logger.LogInformation("User {UserId} locked={Locked} by {ActingUserId}", userId, locked, actingUserId);
        return Result.Success();
    }

    public async Task<int> CountCustomersAsync(CancellationToken ct = default) =>
        (await userManager.GetUsersInRoleAsync(Roles.Customer)).Count;
}
