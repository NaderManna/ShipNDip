using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShipNDip.Application.Common;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Coupons;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Products;
using ShipNDip.Application.Features.Shipping;
using ShipNDip.Application.Features.Users;
using ShipNDip.Domain.Enums;
using ShipNDip.Web.Validation;

namespace ShipNDip.Web.Areas.Admin.ViewModels;

public sealed class ProductListViewModel
{
    public required PagedResult<ProductSummaryDto> Products { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public string? Q { get; init; }
    public int? CategoryId { get; init; }
}

public sealed class ProductFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(4000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(0.001, 100000, ErrorMessage = "Price must be between 0.001 and 100,000 JD."), Display(Name = "Price (JD)")]
    public decimal Price { get; set; }

    [Range(0.001, 100000), Display(Name = "Compare-at price (JD)")]
    public decimal? CompareAtPrice { get; set; }

    [Required, Range(0, 100000), Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    [Required(ErrorMessage = "Please select a category."), Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Visible in store")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Featured on home page")]
    public bool IsFeatured { get; set; }

    [AllowedImage(maxSizeInMb: 2), Display(Name = "Product image")]
    public IFormFile? Image { get; set; }

    [Display(Name = "Remove current image")]
    public bool RemoveImage { get; set; }

    public string? ExistingImageUrl { get; set; }

    public IEnumerable<SelectListItem> CategoryOptions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CompareAtPrice.HasValue && CompareAtPrice <= Price)
            yield return new ValidationResult("The compare-at price must be higher than the price (it is the 'was' price).",
                [nameof(CompareAtPrice)]);
    }

    public ProductUpsertDto ToDto() =>
        new(Name, Description, Price, CompareAtPrice, StockQuantity, CategoryId ?? 0, IsActive, IsFeatured);

    public static ProductFormViewModel FromDto(int id, ProductUpsertDto dto) => new()
    {
        Id = id,
        Name = dto.Name,
        Description = dto.Description,
        Price = dto.Price,
        CompareAtPrice = dto.CompareAtPrice,
        StockQuantity = dto.StockQuantity,
        CategoryId = dto.CategoryId,
        IsActive = dto.IsActive,
        IsFeatured = dto.IsFeatured,
        ExistingImageUrl = dto.ImageUrl
    };
}

public sealed class CategoryFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public CategoryUpsertDto ToDto() => new(Name, Description);
}

public sealed class CouponFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required, RegularExpression(@"^[A-Za-z0-9_-]{3,40}$",
        ErrorMessage = "Use 3-40 letters, numbers, dashes or underscores (no spaces).")]
    public string Code { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    [Display(Name = "Discount type")]
    public DiscountType Type { get; set; } = DiscountType.Percentage;

    [Required, Range(0.001, 100000), Display(Name = "Value (% or JD)")]
    public decimal Value { get; set; }

    [Range(0, 100000), Display(Name = "Minimum order (JD)")]
    public decimal? MinimumOrderAmount { get; set; }

    [DataType(DataType.Date), FutureDate, Display(Name = "Expires on")]
    public DateTime? ExpiresOn { get; set; }

    [Range(1, 1000000), Display(Name = "Usage limit")]
    public int? UsageLimit { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == DiscountType.Percentage && Value > 100)
            yield return new ValidationResult("A percentage discount cannot be more than 100.", [nameof(Value)]);
    }
}

public sealed class ShippingMethodFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    [Required, Range(0, 1000), Display(Name = "Cost (JD)")]
    public decimal Cost { get; set; }

    [Range(0, 100000), Display(Name = "Free shipping over (JD)")]
    public decimal? FreeShippingThreshold { get; set; }

    [Required, StringLength(80), Display(Name = "Estimated delivery")]
    public string EstimatedDelivery { get; set; } = string.Empty;

    [Range(0, 100), Display(Name = "Display order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ShippingMethodUpsertDto ToDto() =>
        new(Name, Description, Cost, FreeShippingThreshold, EstimatedDelivery, DisplayOrder, IsActive);
}

public sealed class OrderListViewModel
{
    public required PagedResult<OrderSummaryDto> Orders { get; init; }
    public OrderStatus? Status { get; init; }
    public string? Q { get; init; }
}

public sealed class UserListViewModel
{
    public required PagedResult<UserDto> Users { get; init; }
    public string? Q { get; init; }
}

public sealed class CouponListViewModel
{
    public required IReadOnlyList<CouponDto> Coupons { get; init; }
}
