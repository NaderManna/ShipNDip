using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShipNDip.Application.Common.Interfaces;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Users;
using ShipNDip.Infrastructure.Identity;
using ShipNDip.Infrastructure.Payments;
using ShipNDip.Infrastructure.Persistence;
using ShipNDip.Infrastructure.Persistence.Repositories;
using ShipNDip.Infrastructure.Persistence.Seed;
using ShipNDip.Infrastructure.Services;

namespace ShipNDip.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the database, Identity, repositories and external services.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration,
        string webRootPath)
    {
        // Database
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

        // Identity
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<ApplicationClaimsPrincipalFactory>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        // Repositories (scoped = one instance per HTTP request, sharing one DbContext)
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IShippingMethodRepository, ShippingMethodRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IWishlistRepository, WishlistRepository>();

        // Cross-cutting services
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.Configure<FileStorageOptions>(o => o.RootPath = webRootPath);
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        // Payments: Stripe when a key is configured, otherwise the built-in test gateway.
        services.Configure<PaymentOptions>(configuration.GetSection(PaymentOptions.SectionName));
        services.AddSingleton<IPaymentGateway>(sp =>
        {
            var paymentOptions = sp.GetRequiredService<IOptions<PaymentOptions>>();
            return paymentOptions.Value.UseStripe
                ? new StripePaymentGateway(paymentOptions)
                : new TestPaymentGateway(paymentOptions);
        });

        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.AddScoped<DbSeeder>();

        return services;
    }
}
