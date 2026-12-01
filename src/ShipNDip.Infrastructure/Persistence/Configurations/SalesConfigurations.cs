using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Infrastructure.Persistence.Configurations;

public sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.Property(c => c.BuyerId).HasMaxLength(450).IsRequired();
        builder.HasIndex(c => c.BuyerId).IsUnique();

        builder.HasMany(c => c.Items)
            .WithOne()
            .HasForeignKey(i => i.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(c => c.TotalQuantity);
    }
}

public sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade); // deleting a product removes it from carts
    }
}

public sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.Property(c => c.Code).HasMaxLength(40).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(200);
        builder.Property(c => c.Value).HasPrecision(18, 3);
        builder.Property(c => c.MinimumOrderAmount).HasPrecision(18, 3);
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(c => c.Code).IsUnique();
    }
}

public sealed class ShippingMethodConfiguration : IEntityTypeConfiguration<ShippingMethod>
{
    public void Configure(EntityTypeBuilder<ShippingMethod> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(80).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(250);
        builder.Property(s => s.EstimatedDelivery).HasMaxLength(80).IsRequired();
        builder.Property(s => s.Cost).HasPrecision(18, 3);
        builder.Property(s => s.FreeShippingThreshold).HasPrecision(18, 3);
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.OrderNumber).HasMaxLength(30).IsRequired();
        builder.Property(o => o.UserId).HasMaxLength(450).IsRequired();
        builder.Property(o => o.CustomerEmail).HasMaxLength(256).IsRequired();
        builder.Property(o => o.ShippingMethodName).HasMaxLength(80).IsRequired();
        builder.Property(o => o.CouponCode).HasMaxLength(40);
        builder.Property(o => o.PaymentReference).HasMaxLength(200);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.PaymentStatus).HasConversion<string>().HasMaxLength(20);

        foreach (var money in new[] { nameof(Order.Subtotal), nameof(Order.DiscountAmount), nameof(Order.ShippingCost), nameof(Order.Total) })
            builder.Property(money).HasPrecision(18, 3);

        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => o.UserId);
        builder.HasIndex(o => o.Status);

        // The address is a value object stored as columns of the Orders table.
        builder.OwnsOne(o => o.ShippingAddress, address =>
        {
            address.Property(a => a.FullName).HasColumnName("ShipFullName").HasMaxLength(100).IsRequired();
            address.Property(a => a.PhoneNumber).HasColumnName("ShipPhone").HasMaxLength(30).IsRequired();
            address.Property(a => a.AddressLine1).HasColumnName("ShipAddressLine1").HasMaxLength(200).IsRequired();
            address.Property(a => a.AddressLine2).HasColumnName("ShipAddressLine2").HasMaxLength(200);
            address.Property(a => a.City).HasColumnName("ShipCity").HasMaxLength(80).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("ShipPostalCode").HasMaxLength(20);
            address.Property(a => a.Country).HasColumnName("ShipCountry").HasMaxLength(60).IsRequired();
        });
        builder.Navigation(o => o.ShippingAddress).IsRequired();

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(o => o.CanBeCancelledByCustomer);
        builder.Ignore(o => o.NextAllowedStatuses);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        // ProductId is a plain column (no foreign key): order history must survive product deletion.
        builder.Property(i => i.ProductName).HasMaxLength(150).IsRequired();
        builder.Property(i => i.ImageUrl).HasMaxLength(300);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 3);
        builder.HasIndex(i => i.ProductId);
        builder.Ignore(i => i.LineTotal);
    }
}
