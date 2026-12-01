using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Dashboard;

namespace ShipNDip.Web.Areas.Admin.Controllers;

public sealed class DashboardController(IDashboardService dashboard) : AdminControllerBase
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await dashboard.GetAsync(ct));
}
