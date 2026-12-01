using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

public class Category : BaseEntity
{
    private readonly List<Product> _products = [];

    private Category() { }

    public Category(string name, string slug, string? description)
    {
        Update(name, slug, description);
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public IReadOnlyCollection<Product> Products => _products;

    public void Update(string name, string slug, string? description)
    {
        Name = Guard.NotEmpty(name, nameof(Name));
        Slug = Guard.NotEmpty(slug, nameof(Slug));
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        MarkUpdated();
    }
}
