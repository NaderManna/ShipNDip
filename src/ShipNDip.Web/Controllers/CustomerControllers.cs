using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Application.Features.Wishlist;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.ViewModels;

namespace ShipNDip.Web.Controllers;

[Authorize]
[Route("orders")]
public sealed class OrdersController(IOrderService orders) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await orders.GetForUserAsync(User.GetUserId(), ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var order = await orders.GetDetailsForUserAsync(User.GetUserId(), id, ct);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var result = await orders.CancelForUserAsync(User.GetUserId(), id, ct);
        if (result.Succeeded)
            this.NotifySuccess("Your order has been cancelled.");
        else
            this.NotifyError(result.Error!);

        return RedirectToAction(nameof(Details), new { id });
    }
}

[Authorize]
[Route("wishlist")]
public sealed class WishlistController(IWishlistService wishlist) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await wishlist.GetAsync(User.GetUserId(), ct));

    [HttpPost("toggle")]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl, CancellationToken ct)
    {
        var result = await wishlist.ToggleAsync(User.GetUserId(), productId, ct);
        if (!result.Succeeded)
            this.NotifyError(result.Error!);
        else
            this.NotifySuccess(result.Value ? "Saved to your wishlist." : "Removed from your wishlist.");

        return this.RedirectToLocal(returnUrl, nameof(Index), "Wishlist");
    }
}

[Authorize]
[Route("reviews")]
public sealed class ReviewsController(IReviewService reviews) : Controller
{
    [HttpPost("")]
    public async Task<IActionResult> Create(ReviewFormModel form, string slug, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            this.NotifyError(firstError);
        }
        else
        {
            var result = await reviews.AddAsync(User.GetUserId(), User.GetFullName(),
                new CreateReviewDto(form.ProductId, form.Rating, form.Title, form.Comment), ct);

            if (result.Succeeded)
                this.NotifySuccess("Thanks! Your review has been published.");
            else
                this.NotifyError(result.Error!);
        }

        return Redirect(Url.Action("Details", "Shop", new { slug }) + "#reviews");
    }
}

[Route("error")]
public sealed class ErrorController : Controller
{
    [Route("{statusCode:int}")]
    [IgnoreAntiforgeryToken]
    public IActionResult Index(int statusCode)
    {
        Response.StatusCode = statusCode;
        ViewBag.TraceId = HttpContext.Items["TraceId"] as string ?? HttpContext.TraceIdentifier;
        return View("Error", statusCode);
    }
}
