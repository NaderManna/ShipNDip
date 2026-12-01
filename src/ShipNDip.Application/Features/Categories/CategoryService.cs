using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Categories;

public sealed record CategoryDto(int Id, string Name, string Slug, string? Description, int ProductCount);

public sealed record CategoryUpsertDto(string Name, string? Description);

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryUpsertDto?> GetForEditAsync(int categoryId, CancellationToken ct = default);
    Task<Result<int>> CreateAsync(CategoryUpsertDto dto, CancellationToken ct = default);
    Task<Result> UpdateAsync(int categoryId, CategoryUpsertDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(int categoryId, CancellationToken ct = default);
}

public sealed class CategoryService(ICategoryRepository categories) : ICategoryService
{
    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default) =>
        categories.ListWithProductCountsAsync(ct);

    public async Task<CategoryUpsertDto?> GetForEditAsync(int categoryId, CancellationToken ct = default)
    {
        var category = await categories.GetByIdAsync(categoryId, ct);
        return category is null ? null : new CategoryUpsertDto(category.Name, category.Description);
    }

    public async Task<Result<int>> CreateAsync(CategoryUpsertDto dto, CancellationToken ct = default)
    {
        var slug = SlugHelper.Generate(dto.Name);
        if (await categories.SlugExistsAsync(slug, null, ct))
            return Result<int>.Failure("A category with this name already exists.");

        var category = new Category(dto.Name, slug, dto.Description);
        await categories.AddAsync(category, ct);
        await categories.SaveChangesAsync(ct);
        return Result<int>.Success(category.Id);
    }

    public async Task<Result> UpdateAsync(int categoryId, CategoryUpsertDto dto, CancellationToken ct = default)
    {
        var category = await categories.GetByIdAsync(categoryId, ct);
        if (category is null)
            return Result.Failure("Category not found.");

        var slug = SlugHelper.Generate(dto.Name);
        if (await categories.SlugExistsAsync(slug, categoryId, ct))
            return Result.Failure("A category with this name already exists.");

        category.Update(dto.Name, slug, dto.Description);
        await categories.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int categoryId, CancellationToken ct = default)
    {
        var category = await categories.GetByIdAsync(categoryId, ct);
        if (category is null)
            return Result.Failure("Category not found.");
        if (await categories.HasProductsAsync(categoryId, ct))
            return Result.Failure("This category still has products. Move or delete them first.");

        categories.Remove(category);
        await categories.SaveChangesAsync(ct);
        return Result.Success();
    }
}
