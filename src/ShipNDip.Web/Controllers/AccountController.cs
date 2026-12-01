using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Cart;
using ShipNDip.Application.Features.Users;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.Services;
using ShipNDip.Web.ViewModels;

namespace ShipNDip.Web.Controllers;

[Route("account")]
public sealed class AccountController(
    IAuthService auth,
    ICartService cartService,
    IBuyerIdProvider buyerIdProvider) : Controller
{
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) =>
        User.Identity?.IsAuthenticated == true
            ? this.RedirectToLocal(returnUrl, "Index", "Home")
            : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await auth.LoginAsync(new LoginDto(model.Email, model.Password, model.RememberMe), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        await MergeGuestCartAsync(result.Value!, ct);
        this.NotifySuccess("Welcome back!");
        return this.RedirectToLocal(model.ReturnUrl, "Index", "Home");
    }

    [HttpGet("register")]
    public IActionResult Register(string? returnUrl = null) => View(new RegisterViewModel { ReturnUrl = returnUrl });

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await auth.RegisterAsync(new RegisterDto(model.FullName, model.Email, model.Password), ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        await MergeGuestCartAsync(result.Value!, ct);
        this.NotifySuccess($"Welcome to ShipNDip, {model.FullName.Split(' ')[0]}!");
        return this.RedirectToLocal(model.ReturnUrl, "Index", "Home");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await auth.LogoutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("access-denied")]
    public IActionResult AccessDenied() => View();

    [Authorize]
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var profile = await auth.GetProfileAsync(User.GetUserId(), ct);
        if (profile is null)
            return NotFound();

        return View(new AccountPageViewModel
        {
            Profile = new ProfileViewModel { FullName = profile.FullName, Email = profile.Email, PhoneNumber = profile.PhoneNumber }
        });
    }

    [Authorize]
    [HttpPost("profile")]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] ProfileViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(nameof(Index), new AccountPageViewModel { Profile = model });

        var result = await auth.UpdateProfileAsync(User.GetUserId(), new UpdateProfileDto(model.FullName, model.PhoneNumber), ct);
        if (result.Succeeded)
            this.NotifySuccess("Your profile has been updated.");
        else
            this.NotifyError(result.Error!);

        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordViewModel model, CancellationToken ct)
    {
        var profile = await auth.GetProfileAsync(User.GetUserId(), ct);
        var page = new AccountPageViewModel
        {
            Profile = new ProfileViewModel { FullName = profile!.FullName, Email = profile.Email, PhoneNumber = profile.PhoneNumber },
            ChangePassword = model
        };

        if (!ModelState.IsValid)
            return View(nameof(Index), page);

        var result = await auth.ChangePasswordAsync(User.GetUserId(), model.CurrentPassword, model.NewPassword, ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("ChangePassword", result.Error!);
            return View(nameof(Index), page);
        }

        this.NotifySuccess("Your password has been changed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task MergeGuestCartAsync(string userId, CancellationToken ct)
    {
        var guestId = buyerIdProvider.GetGuestId();
        if (guestId is null) return;

        await cartService.MergeCartsAsync(guestId, userId, ct);
        buyerIdProvider.ClearGuestId();
    }
}
