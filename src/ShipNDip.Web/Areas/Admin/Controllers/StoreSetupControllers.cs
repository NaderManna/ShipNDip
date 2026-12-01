using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Coupons;
using ShipNDip.Application.Features.Shipping;
using ShipNDip.Web.Areas.Admin.ViewModels;
using ShipNDip.Web.Extensions;

namespace ShipNDip.Web.Areas.Admin.Controllers;

public sealed class CategoriesController(ICategoryService categories) : AdminControllerBase
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await categories.GetAllAsync(ct));

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await categories.CreateAsync(model.ToDto(), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess("Category created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var dto = await categories.GetForEditAsync(id, ct);
        return dto is null ? NotFound() : View("Form", new CategoryFormViewModel { Id = id, Name = dto.Name, Description = dto.Description });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken ct)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await categories.UpdateAsync(id, model.ToDto(), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess("Category updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RedirectWithResult(await categories.DeleteAsync(id, ct), "Category deleted.");
}

public sealed class CouponsController(ICouponService coupons) : AdminControllerBase
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(new CouponListViewModel { Coupons = await coupons.GetAllAsync(ct) });

    [HttpGet]
    public IActionResult Create() => View("Form", new CouponFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CouponFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await coupons.CreateAsync(ToDto(model), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess($"Coupon {model.Code.ToUpperInvariant()} created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var dto = await coupons.GetForEditAsync(id, ct);
        if (dto is null)
            return NotFound();

        return View("Form", new CouponFormViewModel
        {
            Id = id,
            Code = dto.Code,
            Description = dto.Description,
            Type = dto.Type,
            Value = dto.Value,
            MinimumOrderAmount = dto.MinimumOrderAmount,
            ExpiresOn = dto.ExpiresAtUtc is null ? null : DisplayFormat.ToLocal(dto.ExpiresAtUtc.Value).Date,
            UsageLimit = dto.UsageLimit,
            IsActive = dto.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CouponFormViewModel model, CancellationToken ct)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await coupons.UpdateAsync(id, ToDto(model), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess("Coupon updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RedirectWithResult(await coupons.DeleteAsync(id, ct), "Coupon deleted.");

    private static CouponUpsertDto ToDto(CouponFormViewModel m) => new(
        m.Code, m.Description, m.Type, m.Value, m.MinimumOrderAmount,
        m.ExpiresOn is null ? null : DisplayFormat.ToUtcEndOfDay(m.ExpiresOn.Value),
        m.UsageLimit, m.IsActive);
}

public sealed class ShippingMethodsController(IShippingService shipping) : AdminControllerBase
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await shipping.GetAllAsync(ct));

    [HttpGet]
    public IActionResult Create() => View("Form", new ShippingMethodFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(ShippingMethodFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await shipping.CreateAsync(model.ToDto(), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess("Shipping method created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var dto = await shipping.GetForEditAsync(id, ct);
        if (dto is null)
            return NotFound();

        return View("Form", new ShippingMethodFormViewModel
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description,
            Cost = dto.Cost,
            FreeShippingThreshold = dto.FreeShippingThreshold,
            EstimatedDelivery = dto.EstimatedDelivery,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ShippingMethodFormViewModel model, CancellationToken ct)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await shipping.UpdateAsync(id, model.ToDto(), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        this.NotifySuccess("Shipping method updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RedirectWithResult(await shipping.DeleteAsync(id, ct), "Shipping method deleted.");
}
