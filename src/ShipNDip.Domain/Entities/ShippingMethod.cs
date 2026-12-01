using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

public class ShippingMethod : BaseEntity
{
    private ShippingMethod() { }

    public ShippingMethod(string name, string? description, decimal cost, decimal? freeShippingThreshold,
        string estimatedDelivery, int displayOrder, bool isActive = true)
    {
        Update(name, description, cost, freeShippingThreshold, estimatedDelivery, displayOrder, isActive);
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Cost { get; private set; }

    /// <summary>When the order subtotal reaches this amount, shipping is free.</summary>
    public decimal? FreeShippingThreshold { get; private set; }

    public string EstimatedDelivery { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? description, decimal cost, decimal? freeShippingThreshold,
        string estimatedDelivery, int displayOrder, bool isActive)
    {
        Name = Guard.NotEmpty(name, nameof(Name));
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Cost = Money.Round(Guard.NotNegative(cost, nameof(Cost)));
        FreeShippingThreshold = freeShippingThreshold.HasValue ? Money.Round(freeShippingThreshold.Value) : null;
        EstimatedDelivery = Guard.NotEmpty(estimatedDelivery, nameof(EstimatedDelivery));
        DisplayOrder = displayOrder;
        IsActive = isActive;
        MarkUpdated();
    }

    public decimal CalculateCost(decimal orderSubtotal) =>
        FreeShippingThreshold.HasValue && orderSubtotal >= FreeShippingThreshold.Value ? 0m : Cost;
}
