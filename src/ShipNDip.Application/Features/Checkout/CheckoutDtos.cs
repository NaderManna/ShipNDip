using ShipNDip.Application.Features.Cart;
using ShipNDip.Application.Features.Pricing;
using ShipNDip.Application.Features.Shipping;

namespace ShipNDip.Application.Features.Checkout;

public sealed record CheckoutSummaryDto(
    CartDto Cart,
    IReadOnlyList<ShippingOptionDto> ShippingOptions,
    int? SelectedShippingMethodId,
    string? AppliedCouponCode,
    string? CouponError,
    PriceBreakdown Totals);

public sealed record ShippingAddressDto(
    string FullName,
    string PhoneNumber,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? PostalCode);

public sealed record PlaceOrderDto(ShippingAddressDto Address, int ShippingMethodId, string? CouponCode);

public sealed record PlacedOrderDto(int OrderId, string OrderNumber, decimal Total);
