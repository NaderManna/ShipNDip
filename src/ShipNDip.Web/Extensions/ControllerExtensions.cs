using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Common.Interfaces;

namespace ShipNDip.Web.Extensions;

public static class ControllerExtensions
{
    public const string SuccessKey = "Toast.Success";
    public const string ErrorKey = "Toast.Error";

    /// <summary>Shows a green toast on the next page (survives the redirect via TempData).</summary>
    public static void NotifySuccess(this Controller controller, string message) =>
        controller.TempData[SuccessKey] = message;

    public static void NotifyError(this Controller controller, string message) =>
        controller.TempData[ErrorKey] = message;

    /// <summary>Redirects back to a local return URL, or to the fallback action.</summary>
    public static IActionResult RedirectToLocal(this Controller controller, string? returnUrl, string action, string controllerName) =>
        !string.IsNullOrEmpty(returnUrl) && controller.Url.IsLocalUrl(returnUrl)
            ? controller.Redirect(returnUrl)
            : controller.RedirectToAction(action, controllerName);

    /// <summary>Converts an uploaded IFormFile into the framework-free type the Application layer expects.</summary>
    public static FileUpload? ToFileUpload(this IFormFile? file) =>
        file is null || file.Length == 0
            ? null
            : new FileUpload(file.OpenReadStream(), file.FileName, file.ContentType, file.Length);
}
