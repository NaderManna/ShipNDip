using Microsoft.Extensions.Logging;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Products;

public sealed record ProductUpsertDto(
    string Name,
    string Description,
    decimal Price,
    decimal? CompareAtPrice,
    int StockQuantity,
    int CategoryId,
    bool IsActive,
    bool IsFeatured,
    string? ImageUrl = null);

/// <summary>Admin-only create / update / delete operations for products.</summary>
public interface IProductManagementService
{
    Task<ProductUpsertDto?> GetForEditAsync(int productId, CancellationToken ct = default);
    Task<Result<int>> CreateAsync(ProductUpsertDto dto, FileUpload? image, CancellationToken ct = default);
    Task<Result> UpdateAsync(int productId, ProductUpsertDto dto, FileUpload? image, bool removeImage, CancellationToken ct = default);
    Task<Result> UpdateStockAsync(int productId, int quantity, CancellationToken ct = default);
    Task<Result> DeleteAsync(int productId, CancellationToken ct = default);
}

public sealed class ProductManagementService(
    IProductRepository products,
    ICategoryRepository categories,
    IFileStorage fileStorage,
    ILogger<ProductManagementService> logger) : IProductManagementService
{
    private const string ImageFolder = "products";

    public async Task<ProductUpsertDto?> GetForEditAsync(int productId, CancellationToken ct = default)
    {
        var p = await products.GetByIdAsync(productId, ct);
        return p is null
            ? null
            : new ProductUpsertDto(p.Name, p.Description, p.Price, p.CompareAtPrice, p.StockQuantity,
                p.CategoryId, p.IsActive, p.IsFeatured, p.ImageUrl);
    }

    public async Task<Result<int>> CreateAsync(ProductUpsertDto dto, FileUpload? image, CancellationToken ct = default)
    {
        if (await categories.GetByIdAsync(dto.CategoryId, ct) is null)
            return Result<int>.Failure("The selected category does not exist.");

        var slug = await SlugHelper.GenerateUniqueAsync(dto.Name, s => products.SlugExistsAsync(s, null, ct));

        try
        {
            var product = new Product(dto.Name, slug, dto.Description, dto.Price, dto.CompareAtPrice,
                dto.StockQuantity, dto.CategoryId, dto.IsActive, dto.IsFeatured);

            if (image is not null)
                product.SetImage(await fileStorage.SaveAsync(image, ImageFolder, ct));

            await products.AddAsync(product, ct);
            await products.SaveChangesAsync(ct);

            logger.LogInformation("Product {ProductId} '{ProductName}' created", product.Id, product.Name);
            return Result<int>.Success(product.Id);
        }
        catch (DomainException ex)
        {
            return Result<int>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(int productId, ProductUpsertDto dto, FileUpload? image, bool removeImage,
        CancellationToken ct = default)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null)
            return Result.Failure("Product not found.");
        if (await categories.GetByIdAsync(dto.CategoryId, ct) is null)
            return Result.Failure("The selected category does not exist.");

        var slug = product.Name == dto.Name
            ? product.Slug
            : await SlugHelper.GenerateUniqueAsync(dto.Name, s => products.SlugExistsAsync(s, productId, ct));

        try
        {
            product.UpdateDetails(dto.Name, slug, dto.Description, dto.Price, dto.CompareAtPrice,
                dto.CategoryId, dto.IsActive, dto.IsFeatured);
            product.SetStock(dto.StockQuantity);

            if (image is not null || removeImage)
            {
                await fileStorage.DeleteAsync(product.ImageUrl, ct);
                product.SetImage(image is null ? null : await fileStorage.SaveAsync(image, ImageFolder, ct));
            }

            await products.SaveChangesAsync(ct);
            logger.LogInformation("Product {ProductId} updated", productId);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateStockAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null)
            return Result.Failure("Product not found.");

        try
        {
            product.SetStock(quantity);
            await products.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> DeleteAsync(int productId, CancellationToken ct = default)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null)
            return Result.Failure("Product not found.");

        // Past orders keep their own copy of the product name and price, so deleting is safe.
        await fileStorage.DeleteAsync(product.ImageUrl, ct);
        products.Remove(product);
        await products.SaveChangesAsync(ct);

        logger.LogInformation("Product {ProductId} '{ProductName}' deleted", productId, product.Name);
        return Result.Success();
    }
}
