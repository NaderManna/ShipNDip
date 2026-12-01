using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Application.Features.Users;
using ShipNDip.Domain.Enums;
using ShipNDip.Web.Areas.Admin.ViewModels;
using ShipNDip.Web.Extensions;

namespace ShipNDip.Web.Areas.Admin.Controllers;

public sealed class OrdersController(IOrderService orders) : AdminControllerBase
{
    public async Task<IActionResult> Index(OrderStatus? status, string? q, int page = 1, CancellationToken ct = default)
    {
        var result = await orders.SearchAsync(new OrderSearchQuery { Status = status, Search = q, Page = page }, ct);
        return View(new OrderListViewModel { Orders = result, Status = status, Q = q });
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var order = await orders.GetDetailsAsync(id, ct);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, CancellationToken ct) =>
        RedirectWithResult(await orders.UpdateStatusAsync(id, status, ct), $"Order moved to {status}.", nameof(Details), new { id });
}

public sealed class ReviewsController(IReviewService reviews) : AdminControllerBase
{
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default) =>
        View(await reviews.SearchAsync(page, 15, ct));

    [HttpPost]
    public async Task<IActionResult> SetApproval(int id, bool approve, int page = 1, CancellationToken ct = default) =>
        RedirectWithResult(await reviews.SetApprovalAsync(id, approve, ct),
            approve ? "Review is visible again." : "Review hidden from the store.", nameof(Index), new { page });

    [HttpPost]
    public async Task<IActionResult> Delete(int id, int page = 1, CancellationToken ct = default) =>
        RedirectWithResult(await reviews.DeleteAsync(id, ct), "Review deleted.", nameof(Index), new { page });
}

public sealed class UsersController(IUserService users) : AdminControllerBase
{
    public async Task<IActionResult> Index(string? q, int page = 1, CancellationToken ct = default) =>
        View(new UserListViewModel { Users = await users.SearchAsync(q, page, 15, ct), Q = q });

    [HttpPost]
    public async Task<IActionResult> SetAdmin(string id, bool makeAdmin, CancellationToken ct) =>
        RedirectWithResult(await users.SetAdminAsync(id, makeAdmin, User.GetUserId(), ct),
            makeAdmin ? "User is now an admin." : "Admin role removed.");

    [HttpPost]
    public async Task<IActionResult> SetLocked(string id, bool locked, CancellationToken ct) =>
        RedirectWithResult(await users.SetLockedAsync(id, locked, User.GetUserId(), ct),
            locked ? "Account locked." : "Account unlocked.");
}
