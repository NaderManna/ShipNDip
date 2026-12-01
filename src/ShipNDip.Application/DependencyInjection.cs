using Microsoft.Extensions.DependencyInjection;
using ShipNDip.Application.Features.Cart;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Checkout;
using ShipNDip.Application.Features.Coupons;
using ShipNDip.Application.Features.Dashboard;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Pricing;
using ShipNDip.Application.Features.Products;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Application.Features.Shipping;
using ShipNDip.Application.Features.Wishlist;

namespace ShipNDip.Application;

public static class DependencyInjection
{
    /// <summary>Registers every use-case service of the Application layer.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Pricing: each discount strategy is registered separately; DiscountCalculator receives all of them.
        services.AddSingleton<IDiscountStrategy, PercentageDiscountStrategy>();
        services.AddSingleton<IDiscountStrategy, FixedAmountDiscountStrategy>();
        services.AddSingleton<IDiscountCalculator, DiscountCalculator>();
        services.AddSingleton<IPriceCalculator, PriceCalculator>();
        services.AddSingleton<IOrderNumberGenerator, OrderNumberGenerator>();

        // Use cases
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IProductManagementService, ProductManagementService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IShippingService, ShippingService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
