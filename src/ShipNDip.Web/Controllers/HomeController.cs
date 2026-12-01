using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Wishlist;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.ViewModels;

namespace ShipNDip.Web.Controllers;

public sealed class HomeController(
    ICatalogService catalog,
    ICategoryService categories,
    IWishlistService wishlist) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var featured = await catalog.GetFeaturedAsync(8, ct);
        var onSale = await catalog.SearchAsync(new ProductQuery { OnSaleOnly = true, PageSize = 4 }, ct);
        var allCategories = await categories.GetAllAsync(ct);

        return View(new HomeViewModel
        {
            Featured = featured,
            OnSale = onSale.Items,
            Categories = allCategories.Where(c => c.ProductCount > 0).ToList(),
            WishlistIds = User.Identity?.IsAuthenticated == true
                ? await wishlist.GetProductIdsAsync(User.GetUserId(), ct)
                : new HashSet<int>()
        });
    }
}
