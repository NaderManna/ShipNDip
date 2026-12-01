using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

/// <summary>
/// A shopping cart. <see cref="BuyerId"/> is the user id for signed-in customers,
/// or an anonymous id (stored in a cookie) for guests. Guest carts are merged on sign-in.
/// </summary>
public class Cart : BaseEntity
{
    public const int MaxQuantityPerItem = 99;

    private readonly List<CartItem> _items = [];

    private Cart() { }

    public Cart(string buyerId)
    {
        BuyerId = Guard.NotEmpty(buyerId, nameof(BuyerId));
    }

    public string BuyerId { get; private set; } = string.Empty;
    public IReadOnlyCollection<CartItem> Items => _items;

    public int TotalQuantity => _items.Sum(i => i.Quantity);

    public void AddItem(int productId, int quantity)
    {
        Guard.Positive(quantity, nameof(quantity));
        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is null)
            _items.Add(new CartItem(productId, Math.Min(quantity, MaxQuantityPerItem)));
        else
            existing.SetQuantity(Math.Min(existing.Quantity + quantity, MaxQuantityPerItem));
        MarkUpdated();
    }

    public void SetQuantity(int productId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return;

        if (quantity <= 0)
            _items.Remove(item);
        else
            item.SetQuantity(Math.Min(quantity, MaxQuantityPerItem));
        MarkUpdated();
    }

    public void RemoveItem(int productId) => SetQuantity(productId, 0);

    public void Clear()
    {
        _items.Clear();
        MarkUpdated();
    }

    /// <summary>Moves every item of another cart (usually a guest cart) into this one.</summary>
    public void MergeFrom(Cart other)
    {
        foreach (var item in other.Items)
            AddItem(item.ProductId, item.Quantity);
    }
}

public class CartItem : BaseEntity
{
    private CartItem() { }

    internal CartItem(int productId, int quantity)
    {
        ProductId = productId;
        Quantity = Guard.Positive(quantity, nameof(quantity));
    }

    public int CartId { get; private set; }
    public int ProductId { get; private set; }
    public Product? Product { get; private set; }
    public int Quantity { get; private set; }

    internal void SetQuantity(int quantity) => Quantity = Guard.Positive(quantity, nameof(quantity));
}
