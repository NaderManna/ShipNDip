using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Cart;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.Services;

namespace ShipNDip.Web.Controllers;

/// <summary>The shopping cart works for guests too; it is merged into the account on sign-in.</summary>
[Route("cart")]
public sealed class CartController(ICartService cartService, IBuyerIdProvider buyerIdProvider) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await cartService.GetCartAsync(buyerIdProvider.GetBuyerId(), ct));

    [HttpPost("add")]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null, CancellationToken ct = default)
    {
        var result = await cartService.AddItemAsync(buyerIdProvider.GetBuyerId(), productId, quantity, ct);
        if (result.Succeeded)
            this.NotifySuccess("Added to your cart.");
        else
            this.NotifyError(result.Error!);

        return this.RedirectToLocal(returnUrl, nameof(Index), "Cart");
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update(int productId, int quantity, CancellationToken ct)
    {
        var result = await cartService.UpdateQuantityAsync(buyerIdProvider.GetBuyerId(), productId, quantity, ct);
        if (!result.Succeeded)
            this.NotifyError(result.Error!);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("remove")]
    public async Task<IActionResult> Remove(int productId, CancellationToken ct)
    {
        await cartService.RemoveItemAsync(buyerIdProvider.GetBuyerId(), productId, ct);
        this.NotifySuccess("Item removed from your cart.");
        return RedirectToAction(nameof(Index));
    }
}
