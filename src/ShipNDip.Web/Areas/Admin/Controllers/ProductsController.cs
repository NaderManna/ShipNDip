using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Products;
using ShipNDip.Web.Areas.Admin.ViewModels;
using ShipNDip.Web.Extensions;

namespace ShipNDip.Web.Areas.Admin.Controllers;

public sealed class ProductsController(
    ICatalogService catalog,
    IProductManagementService productManagement,
    ICategoryService categories) : AdminControllerBase
{
    public async Task<IActionResult> Index(string? q, int? categoryId, int page = 1, CancellationToken ct = default)
    {
        var products = await catalog.SearchAsync(new ProductQuery
        {
            Search = q,
            CategoryId = categoryId,
            Page = page,
            PageSize = 15,
            IncludeInactive = true
        }, ct);

        return View(new ProductListViewModel
        {
            Products = products,
            Categories = await categories.GetAllAsync(ct),
            Q = q,
            CategoryId = categoryId
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View("Form", await WithCategoriesAsync(new ProductFormViewModel(), ct));

    [HttpPost]
    public async Task<IActionResult> Create(ProductFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View("Form", await WithCategoriesAsync(model, ct));

        var result = await productManagement.CreateAsync(model.ToDto(), model.Image.ToFileUpload(), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", await WithCategoriesAsync(model, ct));
        }

        this.NotifySuccess($"“{model.Name}” was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var dto = await productManagement.GetForEditAsync(id, ct);
        return dto is null ? NotFound() : View("Form", await WithCategoriesAsync(ProductFormViewModel.FromDto(id, dto), ct));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model, CancellationToken ct)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", await WithCategoriesAsync(model, ct));

        var result = await productManagement.UpdateAsync(id, model.ToDto(), model.Image.ToFileUpload(), model.RemoveImage, ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", await WithCategoriesAsync(model, ct));
        }

        this.NotifySuccess($"“{model.Name}” was updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStock(int id, int quantity, CancellationToken ct) =>
        RedirectWithResult(await productManagement.UpdateStockAsync(id, quantity, ct), "Stock updated.");

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RedirectWithResult(await productManagement.DeleteAsync(id, ct), "Product deleted.");

    private async Task<ProductFormViewModel> WithCategoriesAsync(ProductFormViewModel model, CancellationToken ct)
    {
        var all = await categories.GetAllAsync(ct);
        model.CategoryOptions = all.Select(c => new SelectListItem(c.Name, c.Id.ToString()));
        return model;
    }
}
