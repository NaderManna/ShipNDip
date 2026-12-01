using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;
using CartEntity = ShipNDip.Domain.Entities.Cart;

namespace ShipNDip.Application.Features.Cart;

public sealed record CartItemDto(
    int ProductId,
    string Name,
    string Slug,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    int AvailableStock,
    bool IsAvailable)
{
    public decimal LineTotal => Money.Round(UnitPrice * Quantity);
    public bool HasStockIssue => !IsAvailable || Quantity > AvailableStock;
}

public sealed record CartDto(IReadOnlyList<CartItemDto> Items)
{
    public static readonly CartDto Empty = new([]);

    public decimal Subtotal => Money.Round(Items.Sum(i => i.LineTotal));
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public bool IsEmpty => Items.Count == 0;
    public bool HasStockIssues => Items.Any(i => i.HasStockIssue);
}

public interface ICartService
{
    Task<CartDto> GetCartAsync(string buyerId, CancellationToken ct = default);
    Task<int> GetItemCountAsync(string buyerId, CancellationToken ct = default);
    Task<Result> AddItemAsync(string buyerId, int productId, int quantity, CancellationToken ct = default);
    Task<Result> UpdateQuantityAsync(string buyerId, int productId, int quantity, CancellationToken ct = default);
    Task RemoveItemAsync(string buyerId, int productId, CancellationToken ct = default);

    /// <summary>Moves a guest cart into the signed-in user's cart.</summary>
    Task MergeCartsAsync(string guestBuyerId, string userId, CancellationToken ct = default);
}

public sealed class CartService(ICartRepository carts, IProductRepository products) : ICartService
{
    public async Task<CartDto> GetCartAsync(string buyerId, CancellationToken ct = default)
    {
        var cart = await carts.GetByBuyerIdAsync(buyerId, ct);
        if (cart is null)
            return CartDto.Empty;

        var items = cart.Items
            .Where(i => i.Product is not null)
            .Select(i => new CartItemDto(
                i.ProductId,
                i.Product!.Name,
                i.Product.Slug,
                i.Product.ImageUrl,
                i.Product.Price,
                i.Quantity,
                i.Product.StockQuantity,
                i.Product.IsActive && i.Product.IsInStock))
            .ToList();

        return new CartDto(items);
    }

    public async Task<int> GetItemCountAsync(string buyerId, CancellationToken ct = default)
    {
        var cart = await carts.GetByBuyerIdAsync(buyerId, ct);
        return cart?.TotalQuantity ?? 0;
    }

    public async Task<Result> AddItemAsync(string buyerId, int productId, int quantity, CancellationToken ct = default)
    {
        if (quantity <= 0)
            return Result.Failure("Quantity must be at least 1.");

        var product = await products.GetByIdAsync(productId, ct);
        if (product is null || !product.IsActive)
            return Result.Failure("This product is not available.");
        if (!product.IsInStock)
            return Result.Failure($"'{product.Name}' is out of stock.");

        var cart = await carts.GetByBuyerIdAsync(buyerId, ct);
        var alreadyInCart = cart?.Items.FirstOrDefault(i => i.ProductId == productId)?.Quantity ?? 0;
        if (alreadyInCart + quantity > product.StockQuantity)
            return Result.Failure($"Only {product.StockQuantity} unit(s) of '{product.Name}' are available.");

        if (cart is null)
        {
            cart = new CartEntity(buyerId);
            await carts.AddAsync(cart, ct);
        }

        cart.AddItem(productId, quantity);
        await carts.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> UpdateQuantityAsync(string buyerId, int productId, int quantity, CancellationToken ct = default)
    {
        var cart = await carts.GetByBuyerIdAsync(buyerId, ct);
        if (cart is null)
            return Result.Failure("Your cart is empty.");

        if (quantity > 0)
        {
            var product = await products.GetByIdAsync(productId, ct);
            if (product is null)
                return Result.Failure("This product is no longer available.");
            if (quantity > product.StockQuantity)
                return Result.Failure($"Only {product.StockQuantity} unit(s) of '{product.Name}' are available.");
        }

        cart.SetQuantity(productId, quantity);
        await carts.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task RemoveItemAsync(string buyerId, int productId, CancellationToken ct = default)
    {
        var cart = await carts.GetByBuyerIdAsync(buyerId, ct);
        if (cart is null) return;

        cart.RemoveItem(productId);
        await carts.SaveChangesAsync(ct);
    }

    public async Task MergeCartsAsync(string guestBuyerId, string userId, CancellationToken ct = default)
    {
        if (guestBuyerId == userId) return;

        var guestCart = await carts.GetByBuyerIdAsync(guestBuyerId, ct);
        if (guestCart is null || guestCart.Items.Count == 0) return;

        var userCart = await carts.GetByBuyerIdAsync(userId, ct);
        if (userCart is null)
        {
            userCart = new CartEntity(userId);
            await carts.AddAsync(userCart, ct);
        }

        userCart.MergeFrom(guestCart);
        carts.Remove(guestCart);
        await carts.SaveChangesAsync(ct);
    }
}
