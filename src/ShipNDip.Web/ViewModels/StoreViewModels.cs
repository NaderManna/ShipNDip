using System.ComponentModel.DataAnnotations;
using ShipNDip.Application.Common;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Checkout;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Web.Validation;

namespace ShipNDip.Web.ViewModels;

public sealed class HomeViewModel
{
    public required IReadOnlyList<ProductSummaryDto> Featured { get; init; }
    public required IReadOnlyList<ProductSummaryDto> OnSale { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public IReadOnlySet<int> WishlistIds { get; init; } = new HashSet<int>();
}

/// <summary>Query-string filters for the shop page. Bound with [FromQuery] and validated like any form.</summary>
public sealed class ShopFilter
{
    [StringLength(100)]
    public string? Q { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [Range(0, 100000, ErrorMessage = "Minimum price must be a positive amount.")]
    public decimal? MinPrice { get; set; }

    [Range(0, 100000, ErrorMessage = "Maximum price must be a positive amount.")]
    public decimal? MaxPrice { get; set; }

    public bool InStock { get; set; }
    public bool OnSale { get; set; }
    public ProductSort Sort { get; set; } = ProductSort.Newest;

    [Range(1, 10000)]
    public int Page { get; set; } = 1;

    public bool HasFilters => !string.IsNullOrWhiteSpace(Q) || !string.IsNullOrWhiteSpace(Category)
                              || MinPrice.HasValue || MaxPrice.HasValue || InStock || OnSale;

    public ProductQuery ToQuery() => new()
    {
        Search = Q,
        CategorySlug = Category,
        MinPrice = MinPrice,
        MaxPrice = MaxPrice,
        InStockOnly = InStock,
        OnSaleOnly = OnSale,
        Sort = Sort,
        Page = Page,
        PageSize = 12
    };

    /// <summary>Route values for building pagination links that keep the current filters.</summary>
    public Dictionary<string, string?> ToRouteValues(int page) => new()
    {
        ["q"] = Q,
        ["category"] = Category,
        ["minPrice"] = MinPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["maxPrice"] = MaxPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["inStock"] = InStock ? "true" : null,
        ["onSale"] = OnSale ? "true" : null,
        ["sort"] = Sort == ProductSort.Newest ? null : Sort.ToString(),
        ["page"] = page.ToString()
    };
}

public sealed class ShopIndexViewModel
{
    public required PagedResult<ProductSummaryDto> Products { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public required ShopFilter Filter { get; init; }
    public IReadOnlySet<int> WishlistIds { get; init; } = new HashSet<int>();

    public string Title => Categories.FirstOrDefault(c => c.Slug == Filter.Category)?.Name
                           ?? (string.IsNullOrWhiteSpace(Filter.Q) ? "All products" : $"Results for “{Filter.Q}”");
}

public sealed class ReviewFormModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5 stars.")]
    public int Rating { get; set; } = 5;

    [Required, StringLength(120, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10, ErrorMessage = "Your review must be between 10 and 2000 characters.")]
    public string Comment { get; set; } = string.Empty;
}

public sealed class ProductDetailsViewModel
{
    public required ProductDetailsDto Details { get; init; }
    public bool InWishlist { get; init; }
    public ReviewEligibility? ReviewEligibility { get; init; }
    public ReviewFormModel ReviewForm { get; init; } = new();
    public ProductSummaryDto Product => Details.Product;
}

public sealed class CheckoutForm
{
    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, JordanPhone, Display(Name = "Mobile number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(200), Display(Name = "Street address")]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(200), Display(Name = "Building, floor, apartment (optional)")]
    public string? AddressLine2 { get; set; }

    [Required, StringLength(80)]
    public string City { get; set; } = "Amman";

    [RegularExpression(@"^\d{5}$", ErrorMessage = "Postal code must be 5 digits."), Display(Name = "Postal code (optional)")]
    public string? PostalCode { get; set; }

    [Required(ErrorMessage = "Please choose a shipping method."), Display(Name = "Shipping method")]
    public int? ShippingMethodId { get; set; }

    [StringLength(40), Display(Name = "Coupon code")]
    public string? CouponCode { get; set; }

    public static readonly IReadOnlyList<string> JordanCities =
    [
        "Amman", "Zarqa", "Irbid", "Aqaba", "Salt", "Madaba", "Jerash", "Ajloun", "Karak", "Mafraq", "Tafilah", "Ma'an"
    ];

    public PlaceOrderDto ToDto() => new(
        new ShippingAddressDto(FullName, PhoneNumber, AddressLine1, AddressLine2, City, PostalCode),
        ShippingMethodId ?? 0,
        CouponCode);
}

public sealed class CheckoutViewModel
{
    public required CheckoutSummaryDto Summary { get; init; }
    public required CheckoutForm Form { get; init; }
    public required string PaymentProvider { get; init; }
    public bool IsTestMode { get; init; }
}

public sealed class TestPaymentViewModel
{
    public int OrderId { get; init; }
    public required string SessionId { get; init; }
    public required string OrderNumber { get; init; }
    public decimal Total { get; init; }
}
