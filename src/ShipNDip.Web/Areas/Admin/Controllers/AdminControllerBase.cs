using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using ShipNDip.Application.Common;
using ShipNDip.Domain.Constants;
using ShipNDip.Web.Extensions;

namespace ShipNDip.Web.Areas.Admin.Controllers;

/// <summary>Every admin controller inherits the Admin area and the Admin-role requirement from here.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : Controller
{
    /// <summary>Shows a toast for the result and redirects to the list page.</summary>
    protected IActionResult RedirectWithResult(Result result, string successMessage, string action = "Index", object? routeValues = null)
    {
        if (result.Succeeded)
            this.NotifySuccess(successMessage);
        else
            this.NotifyError(result.Error!);

        return RedirectToAction(action, routeValues);
    }

    /// <summary>
    /// Always stays inside the Admin area. Without this, a controller name that also exists on the
    /// customer side (Orders, Reviews) could resolve to the customer's attribute route instead.
    /// </summary>
    public override RedirectToActionResult RedirectToAction(string? actionName, string? controllerName, object? routeValues, string? fragment)
    {
        var values = new RouteValueDictionary(routeValues) { ["area"] = "Admin" };
        return base.RedirectToAction(actionName, controllerName, values, fragment);
    }
}
