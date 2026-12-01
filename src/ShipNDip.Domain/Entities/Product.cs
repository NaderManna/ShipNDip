using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

public class Product : BaseEntity
{
    private readonly List<Review> _reviews = [];

    private Product() { }

    public Product(string name, string slug, string description, decimal price, decimal? compareAtPrice,
        int stockQuantity, int categoryId, bool isActive = true, bool isFeatured = false)
    {
        UpdateDetails(name, slug, description, price, compareAtPrice, categoryId, isActive, isFeatured);
        SetStock(stockQuantity);
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }

    /// <summary>The "was" price. When higher than <see cref="Price"/> the product is on sale.</summary>
    public decimal? CompareAtPrice { get; private set; }

    public int StockQuantity { get; private set; }
    public string? ImageUrl { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsFeatured { get; private set; }

    public int CategoryId { get; private set; }
    public Category? Category { get; private set; }

    public IReadOnlyCollection<Review> Reviews => _reviews;

    public bool IsInStock => StockQuantity > 0;
    public bool IsOnSale => CompareAtPrice.HasValue && CompareAtPrice > Price;

    public void UpdateDetails(string name, string slug, string description, decimal price, decimal? compareAtPrice,
        int categoryId, bool isActive, bool isFeatured)
    {
        Name = Guard.NotEmpty(name, nameof(Name));
        Slug = Guard.NotEmpty(slug, nameof(Slug));
        Description = Guard.NotEmpty(description, nameof(Description));
        Price = Money.Round(Guard.NotNegative(price, nameof(Price)));
        CompareAtPrice = compareAtPrice.HasValue ? Money.Round(compareAtPrice.Value) : null;
        CategoryId = Guard.Positive(categoryId, nameof(CategoryId));
        IsActive = isActive;
        IsFeatured = isFeatured;
        MarkUpdated();
    }

    public void SetImage(string? imageUrl)
    {
        ImageUrl = imageUrl;
        MarkUpdated();
    }

    public void SetStock(int quantity)
    {
        StockQuantity = Guard.NotNegative(quantity, nameof(StockQuantity));
        MarkUpdated();
    }

    public void DecreaseStock(int quantity)
    {
        Guard.Positive(quantity, nameof(quantity));
        if (quantity > StockQuantity)
            throw new DomainException($"Only {StockQuantity} unit(s) of '{Name}' left in stock.");
        StockQuantity -= quantity;
        MarkUpdated();
    }

    public void IncreaseStock(int quantity)
    {
        StockQuantity += Guard.Positive(quantity, nameof(quantity));
        MarkUpdated();
    }
}
