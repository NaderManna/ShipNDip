using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Cart;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Web.Services;

namespace ShipNDip.Web.ViewComponents;

/// <summary>The item count shown on the cart icon in the header (on every page).</summary>
public sealed class CartBadgeViewComponent(ICartService cartService, IBuyerIdProvider buyerIdProvider) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        // Avoid creating a guest cookie just to render the header.
        var buyerId = User.Identity?.IsAuthenticated == true ? buyerIdProvider.GetBuyerId() : buyerIdProvider.GetGuestId();
        var count = buyerId is null ? 0 : await cartService.GetItemCountAsync(buyerId);
        return View(count);
    }
}

/// <summary>The category navigation strip in the header.</summary>
public sealed class CategoryMenuViewComponent(ICategoryService categoryService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string? activeSlug = null)
    {
        var categories = await categoryService.GetAllAsync();
        ViewBag.ActiveSlug = activeSlug ?? HttpContext.Request.Query["category"].ToString();
        return View(categories.Where(c => c.ProductCount > 0).ToList());
    }
}
