using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Application.Features.Wishlist;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.ViewModels;

namespace ShipNDip.Web.Controllers;

[Route("shop")]
public sealed class ShopController(
    ICatalogService catalog,
    ICategoryService categories,
    IWishlistService wishlist,
    IReviewService reviews) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] ShopFilter filter, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            // Ignore invalid filter values instead of failing the whole page.
            filter.MinPrice = null;
            filter.MaxPrice = null;
            filter.Page = 1;
        }

        var products = await catalog.SearchAsync(filter.ToQuery(), ct);

        return View(new ShopIndexViewModel
        {
            Products = products,
            Categories = (await categories.GetAllAsync(ct)).Where(c => c.ProductCount > 0).ToList(),
            Filter = filter,
            WishlistIds = await GetWishlistIdsAsync(ct)
        });
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var details = await catalog.GetDetailsAsync(slug, ct);
        if (details is null)
            return NotFound();

        var isSignedIn = User.Identity?.IsAuthenticated == true;
        var wishlistIds = await GetWishlistIdsAsync(ct);

        return View(new ProductDetailsViewModel
        {
            Details = details,
            InWishlist = wishlistIds.Contains(details.Product.Id),
            ReviewEligibility = isSignedIn
                ? await reviews.GetEligibilityAsync(User.GetUserId(), details.Product.Id, ct)
                : null,
            ReviewForm = new ReviewFormModel { ProductId = details.Product.Id }
        });
    }

    private async Task<IReadOnlySet<int>> GetWishlistIdsAsync(CancellationToken ct) =>
        User.Identity?.IsAuthenticated == true
            ? await wishlist.GetProductIdsAsync(User.GetUserId(), ct)
            : new HashSet<int>();
}
