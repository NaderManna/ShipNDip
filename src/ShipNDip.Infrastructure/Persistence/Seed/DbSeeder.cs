using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShipNDip.Domain.Constants;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;
using ShipNDip.Domain.ValueObjects;
using ShipNDip.Infrastructure.Identity;

namespace ShipNDip.Infrastructure.Persistence.Seed;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public string? DemoCustomerEmail { get; set; }
    public string? DemoCustomerPassword { get; set; }
}

/// <summary>
/// Applies pending migrations and fills an empty database with roles, accounts and a sample catalog,
/// so the store is ready to demo on first run. Every step is skipped if its data already exists.
/// </summary>
public sealed class DbSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<SeedOptions> options,
    ILogger<DbSeeder> logger)
{
    private readonly SeedOptions _options = options.Value;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        await EnsureUserAsync(_options.AdminEmail, _options.AdminPassword, "ShipNDip Admin", Roles.Admin);
        var customer = await EnsureUserAsync(_options.DemoCustomerEmail, _options.DemoCustomerPassword, "Lina Haddad", Roles.Customer);

        if (!await db.Categories.AnyAsync(ct))
        {
            // All-or-nothing: if any step fails, nothing is half-seeded and the next start tries again.
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await SeedCatalogAsync(ct);
            await SeedShippingAndCouponsAsync(ct);
            if (customer is not null)
                await SeedDemoOrdersAndReviewsAsync(customer, ct);
            await transaction.CommitAsync(ct);
            logger.LogInformation("Sample catalog seeded");
        }
    }

    private async Task<ApplicationUser?> EnsureUserAsync(string? email, string? password, string fullName, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return null;

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Could not create seed user {Email}: {Errors}", email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return null;
            }
            logger.LogInformation("Seed user {Email} created with role {Role}", email, role);
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private async Task SeedCatalogAsync(CancellationToken ct)
    {
        var categories = new Dictionary<string, Category>
        {
            ["electronics"] = new("Electronics", "electronics", "Gadgets and accessories that keep you connected."),
            ["home-kitchen"] = new("Home & Kitchen", "home-kitchen", "Everyday essentials for a cosy, well-run home."),
            ["fashion"] = new("Fashion", "fashion", "Timeless pieces and accessories for every day."),
            ["sports"] = new("Sports & Outdoors", "sports", "Gear for training, running and the great outdoors."),
            ["beauty"] = new("Beauty & Care", "beauty", "Skin, hair and self-care favourites."),
            ["stationery"] = new("Books & Stationery", "stationery", "Notebooks, pens and desk companions.")
        };
        db.Categories.AddRange(categories.Values);
        await db.SaveChangesAsync(ct);

        Product P(string cat, string name, string desc, decimal price, decimal? was, int stock, bool featured = false) =>
            new(name, Application.Common.SlugHelper.Generate(name), desc, price, was, stock, categories[cat].Id, true, featured);

        db.Products.AddRange(
            P("electronics", "Wireless Earbuds Pro", "Active noise cancellation, 30-hour battery with the charging case and a sweat-resistant design for workouts and commutes.", 39.900m, 49.900m, 40, true),
            P("electronics", "Smart Fitness Watch", "Track heart rate, sleep and 20+ sports modes. Bright AMOLED display and up to 10 days of battery life.", 59.000m, null, 25, true),
            P("electronics", "Portable Bluetooth Speaker", "Rich 360° sound, IPX7 waterproofing and 14 hours of playtime. Perfect for picnics in Ajloun.", 24.500m, null, 60),
            P("electronics", "20,000 mAh Power Bank", "Charge your phone up to five times. Dual USB-C ports with 22.5W fast charging.", 18.750m, null, 3),
            P("electronics", "65W USB-C Fast Charger", "Compact GaN charger that powers laptops, tablets and phones from a single plug.", 14.900m, 17.500m, 80),
            P("home-kitchen", "Ceramic Pour-Over Coffee Set", "Hand-glazed dripper, carafe and two cups for a slow, perfect morning brew.", 22.000m, null, 18, true),
            P("home-kitchen", "Insulated Steel Water Bottle", "Keeps drinks cold for 24 hours or hot for 12. Leak-proof lid, 750 ml.", 9.500m, 12.000m, 120),
            P("home-kitchen", "Non-Stick Frying Pan 28cm", "Granite-coated, PFOA-free and suitable for every hob, including induction.", 17.250m, null, 35),
            P("home-kitchen", "Ultrasonic Aroma Diffuser", "Whisper-quiet diffuser with seven ambient light colours and auto shut-off.", 15.900m, null, 0),
            P("fashion", "Classic Leather Wallet", "Full-grain leather bifold with RFID protection and room for eight cards.", 16.500m, null, 50),
            P("fashion", "Canvas Weekender Bag", "Water-resistant waxed canvas with leather trims. Fits a weekend in Aqaba.", 34.000m, null, 22, true),
            P("fashion", "Polarized Sunglasses", "UV400 polarized lenses in a lightweight frame built for bright Jordanian summers.", 21.000m, 27.500m, 45),
            P("fashion", "Everyday Cotton Hoodie", "Soft brushed-cotton hoodie with a relaxed fit. Unisex.", 19.900m, null, 70),
            P("sports", "Premium Yoga Mat 6mm", "Non-slip, extra-cushioned mat with an alignment guide and carry strap.", 13.500m, null, 40),
            P("sports", "Adjustable Dumbbell 10kg", "Quick-change weight plates from 2 to 10 kg with a secure-grip handle.", 38.000m, 44.000m, 4),
            P("sports", "Reflective Running Belt", "Holds your phone, keys and cards without bouncing. Reflective for night runs.", 7.250m, null, 90),
            P("beauty", "Argan Oil Hair Serum", "Lightweight serum that tames frizz and adds shine without weighing hair down.", 11.900m, null, 55, true),
            P("beauty", "Vitamin C Face Serum", "15% vitamin C with hyaluronic acid for a brighter, more even complexion.", 14.500m, 18.000m, 38),
            P("beauty", "Olive Oil Soap Gift Set", "Four handmade soaps using cold-pressed Jordanian olive oil. Gentle on every skin type.", 6.750m, null, 65),
            P("stationery", "Hardcover Dotted Journal", "A5, 160 pages of thick 120gsm paper that resists bleed-through.", 8.900m, null, 75),
            P("stationery", "Fountain Pen Gift Set", "Smooth medium nib, two ink cartridges and a converter in a gift box.", 12.500m, null, 2));

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedShippingAndCouponsAsync(CancellationToken ct)
    {
        db.ShippingMethods.AddRange(
            new ShippingMethod("Standard Delivery", "Delivered anywhere in Jordan.", 3.000m, 50.000m, "2-4 business days", 1),
            new ShippingMethod("Express Delivery", "Priority delivery inside Amman and Zarqa.", 5.000m, null, "Next business day", 2),
            new ShippingMethod("Store Pickup", "Collect from our Amman pickup point.", 0m, null, "Ready within 24 hours", 3));

        db.Coupons.AddRange(
            new Coupon("WELCOME10", "10% off your first order", DiscountType.Percentage, 10, null, null, null),
            new Coupon("SAVE5", "5 JD off orders over 30 JD", DiscountType.FixedAmount, 5.000m, 30.000m, null, 500),
            new Coupon("SUMMER25", "Summer sale (expired)", DiscountType.Percentage, 25, null, DateTime.UtcNow.AddDays(-30), null));

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedDemoOrdersAndReviewsAsync(ApplicationUser customer, CancellationToken ct)
    {
        var products = await db.Products.ToDictionaryAsync(p => p.Name, ct);
        // A value object owned by an entity must be a separate instance per owner, so build one per order.
        Address NewAddress() => new(customer.FullName, "0791234567", "Rainbow Street 12", "Apartment 3", "Amman", "11181");

        Order CreateOrder(string number, decimal shipping, params (string Name, int Qty)[] lines)
        {
            var items = lines.Select(l =>
            {
                var p = products[l.Name];
                p.DecreaseStock(l.Qty);
                return new OrderItem(p.Id, p.Name, p.ImageUrl, p.Price, l.Qty);
            });
            return new Order(number, customer.Id, customer.Email!, NewAddress(), "Standard Delivery", shipping, null, 0, items);
        }

        var delivered = CreateOrder("SND-DEMO-0001", 3.000m, ("Wireless Earbuds Pro", 1), ("Ceramic Pour-Over Coffee Set", 1));
        delivered.MarkPaid("seed-payment-1");
        delivered.ChangeStatus(OrderStatus.Processing);
        delivered.ChangeStatus(OrderStatus.Shipped);
        delivered.ChangeStatus(OrderStatus.Delivered);

        var processing = CreateOrder("SND-DEMO-0002", 0m, ("Canvas Weekender Bag", 1), ("Argan Oil Hair Serum", 2));
        processing.MarkPaid("seed-payment-2");
        processing.ChangeStatus(OrderStatus.Processing);

        db.Orders.AddRange(delivered, processing);

        db.Reviews.AddRange(
            new Review(products["Wireless Earbuds Pro"].Id, customer.Id, customer.FullName, 5, "Crystal clear sound",
                "Noise cancelling works great on the bus and the battery easily lasts my whole week."),
            new Review(products["Ceramic Pour-Over Coffee Set"].Id, customer.Id, customer.FullName, 4, "Beautiful set",
                "Looks lovely on the counter and makes a smooth cup. Wish the carafe were a bit bigger."),
            new Review(products["Wireless Earbuds Pro"].Id, "seed-reviewer-1", "Omar K.", 4, "Great value",
                "Comfortable fit and solid bass for the price. Delivery to Irbid took two days."),
            new Review(products["Smart Fitness Watch"].Id, "seed-reviewer-2", "Sara M.", 5, "My daily companion",
                "Sleep tracking is surprisingly accurate and I only charge it once a week."),
            new Review(products["Canvas Weekender Bag"].Id, "seed-reviewer-3", "Yazan A.", 5, "Perfect for trips",
                "Took it to Wadi Rum and it survived the sand. Feels premium."));

        await db.SaveChangesAsync(ct);
    }
}
