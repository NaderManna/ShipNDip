using ShipNDip.Application.Features.Reviews;

namespace ShipNDip.Application.Features.Catalog;

public enum ProductSort
{
    Newest,
    PriceLowToHigh,
    PriceHighToLow,
    NameAToZ
}

/// <summary>Search, filter, sort and paging options for the product list.</summary>
public sealed record ProductQuery
{
    public string? Search { get; init; }
    public string? CategorySlug { get; init; }
    public int? CategoryId { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool InStockOnly { get; init; }
    public bool OnSaleOnly { get; init; }
    public ProductSort Sort { get; init; } = ProductSort.Newest;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 12;

    /// <summary>Admins can see hidden (inactive) products; customers never can.</summary>
    public bool IncludeInactive { get; init; }
}

public sealed record ProductSummaryDto(
    int Id,
    string Name,
    string Slug,
    decimal Price,
    decimal? CompareAtPrice,
    string? ImageUrl,
    string CategoryName,
    int StockQuantity,
    bool IsActive,
    bool IsFeatured,
    double AverageRating,
    int ReviewCount)
{
    public bool IsInStock => StockQuantity > 0;
    public bool IsOnSale => CompareAtPrice.HasValue && CompareAtPrice > Price;

    public int DiscountPercent => IsOnSale
        ? (int)Math.Round((1 - Price / CompareAtPrice!.Value) * 100)
        : 0;
}

public sealed record ProductDetailsDto(
    ProductSummaryDto Product,
    string Description,
    string CategorySlug,
    IReadOnlyList<ReviewDto> Reviews,
    IReadOnlyList<ProductSummaryDto> RelatedProducts);
