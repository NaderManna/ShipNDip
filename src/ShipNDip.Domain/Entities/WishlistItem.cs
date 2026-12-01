using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

public class WishlistItem : BaseEntity
{
    private WishlistItem() { }

    public WishlistItem(string userId, int productId)
    {
        UserId = Guard.NotEmpty(userId, nameof(UserId));
        ProductId = productId;
    }

    public string UserId { get; private set; } = string.Empty;
    public int ProductId { get; private set; }
    public Product? Product { get; private set; }
}
