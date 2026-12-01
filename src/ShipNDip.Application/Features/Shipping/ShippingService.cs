using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Shipping;

public sealed record ShippingMethodDto(
    int Id,
    string Name,
    string? Description,
    decimal Cost,
    decimal? FreeShippingThreshold,
    string EstimatedDelivery,
    int DisplayOrder,
    bool IsActive);

public sealed record ShippingMethodUpsertDto(
    string Name,
    string? Description,
    decimal Cost,
    decimal? FreeShippingThreshold,
    string EstimatedDelivery,
    int DisplayOrder,
    bool IsActive);

/// <summary>A shipping choice shown at checkout, with the cost for the current order.</summary>
public sealed record ShippingOptionDto(
    int Id,
    string Name,
    string? Description,
    string EstimatedDelivery,
    decimal Cost,
    decimal BaseCost,
    decimal? FreeShippingThreshold)
{
    public bool IsFree => Cost == 0;
}

public interface IShippingService
{
    Task<IReadOnlyList<ShippingOptionDto>> GetOptionsAsync(decimal orderAmount, CancellationToken ct = default);

    Task<IReadOnlyList<ShippingMethodDto>> GetAllAsync(CancellationToken ct = default);
    Task<ShippingMethodUpsertDto?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<Result<int>> CreateAsync(ShippingMethodUpsertDto dto, CancellationToken ct = default);
    Task<Result> UpdateAsync(int id, ShippingMethodUpsertDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(int id, CancellationToken ct = default);
}

public sealed class ShippingService(IShippingMethodRepository methods) : IShippingService
{
    public async Task<IReadOnlyList<ShippingOptionDto>> GetOptionsAsync(decimal orderAmount, CancellationToken ct = default)
    {
        var active = await methods.GetOrderedAsync(activeOnly: true, ct);
        return active
            .Select(m => new ShippingOptionDto(m.Id, m.Name, m.Description, m.EstimatedDelivery,
                m.CalculateCost(orderAmount), m.Cost, m.FreeShippingThreshold))
            .ToList();
    }

    public async Task<IReadOnlyList<ShippingMethodDto>> GetAllAsync(CancellationToken ct = default)
    {
        var all = await methods.GetOrderedAsync(activeOnly: false, ct);
        return all
            .Select(m => new ShippingMethodDto(m.Id, m.Name, m.Description, m.Cost, m.FreeShippingThreshold,
                m.EstimatedDelivery, m.DisplayOrder, m.IsActive))
            .ToList();
    }

    public async Task<ShippingMethodUpsertDto?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        var m = await methods.GetByIdAsync(id, ct);
        return m is null
            ? null
            : new ShippingMethodUpsertDto(m.Name, m.Description, m.Cost, m.FreeShippingThreshold,
                m.EstimatedDelivery, m.DisplayOrder, m.IsActive);
    }

    public async Task<Result<int>> CreateAsync(ShippingMethodUpsertDto dto, CancellationToken ct = default)
    {
        try
        {
            var method = new ShippingMethod(dto.Name, dto.Description, dto.Cost, dto.FreeShippingThreshold,
                dto.EstimatedDelivery, dto.DisplayOrder, dto.IsActive);
            await methods.AddAsync(method, ct);
            await methods.SaveChangesAsync(ct);
            return Result<int>.Success(method.Id);
        }
        catch (DomainException ex)
        {
            return Result<int>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(int id, ShippingMethodUpsertDto dto, CancellationToken ct = default)
    {
        var method = await methods.GetByIdAsync(id, ct);
        if (method is null)
            return Result.Failure("Shipping method not found.");

        try
        {
            method.Update(dto.Name, dto.Description, dto.Cost, dto.FreeShippingThreshold,
                dto.EstimatedDelivery, dto.DisplayOrder, dto.IsActive);
            await methods.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken ct = default)
    {
        var method = await methods.GetByIdAsync(id, ct);
        if (method is null)
            return Result.Failure("Shipping method not found.");

        methods.Remove(method);
        await methods.SaveChangesAsync(ct);
        return Result.Success();
    }
}
