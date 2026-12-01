using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipNDip.Application.Features.Checkout;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Users;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.ViewModels;

namespace ShipNDip.Web.Controllers;

[Authorize]
[Route("checkout")]
public sealed class CheckoutController(
    ICheckoutService checkout,
    IOrderService orders,
    IAuthService auth,
    ILogger<CheckoutController> logger) : Controller
{
    private const string IntentRefresh = "refresh";

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var profile = await auth.GetProfileAsync(User.GetUserId(), ct);
        var form = new CheckoutForm
        {
            FullName = profile?.FullName ?? User.GetFullName(),
            PhoneNumber = profile?.PhoneNumber ?? string.Empty
        };

        return await RenderCheckoutAsync(form, ct);
    }

    /// <summary>
    /// One form, two intents: "refresh" recalculates totals when the shipping method or coupon changes,
    /// "place" validates everything, creates the order and sends the customer to payment.
    /// </summary>
    [HttpPost("")]
    public async Task<IActionResult> Index(CheckoutForm form, string? intent, CancellationToken ct)
    {
        if (intent == IntentRefresh)
        {
            ModelState.Clear(); // only recalculating; do not show validation errors yet
            return await RenderCheckoutAsync(form, ct);
        }

        if (!ModelState.IsValid)
            return await RenderCheckoutAsync(form, ct);

        var userId = User.GetUserId();
        var placed = await checkout.PlaceOrderAsync(userId, User.GetEmail(), form.ToDto(), ct);
        if (!placed.Succeeded)
        {
            ModelState.AddModelError(string.Empty, placed.Error!);
            return await RenderCheckoutAsync(form, ct);
        }

        return await StartPaymentAsync(placed.Value!.OrderId, ct);
    }

    /// <summary>Retry payment for a pending order (from the order details page).</summary>
    [HttpPost("pay/{orderId:int}")]
    public Task<IActionResult> Pay(int orderId, CancellationToken ct) => StartPaymentAsync(orderId, ct);

    /// <summary>Simulated card page, used only when no real payment provider is configured.</summary>
    [HttpGet("test-payment")]
    public async Task<IActionResult> TestPayment(int orderId, string sessionId, CancellationToken ct)
    {
        if (!checkout.IsPaymentTestMode)
            return NotFound();

        var order = await orders.GetDetailsForUserAsync(User.GetUserId(), orderId, ct);
        if (order is null)
            return NotFound();

        return View(new TestPaymentViewModel
        {
            OrderId = orderId,
            SessionId = sessionId,
            OrderNumber = order.Summary.OrderNumber,
            Total = order.Summary.Total
        });
    }

    [HttpGet("success")]
    public async Task<IActionResult> Success(int orderId, [FromQuery(Name = "session_id")] string sessionId, CancellationToken ct)
    {
        var confirmed = await checkout.ConfirmPaymentAsync(orderId, User.GetUserId(), sessionId, ct);
        if (!confirmed.Succeeded)
        {
            this.NotifyError(confirmed.Error!);
            return RedirectToAction("Details", "Orders", new { id = orderId });
        }

        var order = await orders.GetDetailsForUserAsync(User.GetUserId(), orderId, ct);
        return order is null ? RedirectToAction("Index", "Orders") : View(order);
    }

    [HttpGet("cancelled")]
    public IActionResult Cancelled(int orderId)
    {
        this.NotifyError("Payment was cancelled. Your order is saved; you can pay for it any time from this page.");
        return RedirectToAction("Details", "Orders", new { id = orderId });
    }

    private async Task<IActionResult> StartPaymentAsync(int orderId, CancellationToken ct)
    {
        // {CHECKOUT_SESSION_ID} is replaced by the payment provider, so it is appended unencoded.
        var successUrl = Url.Action(nameof(Success), "Checkout", new { orderId }, Request.Scheme) + "&session_id={CHECKOUT_SESSION_ID}";
        var cancelUrl = Url.Action(nameof(Cancelled), "Checkout", new { orderId }, Request.Scheme)!;

        try
        {
            var payment = await checkout.StartPaymentAsync(orderId, User.GetUserId(), successUrl, cancelUrl, ct);
            if (payment.Succeeded)
                return Redirect(payment.Value!);

            this.NotifyError(payment.Error!);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The order exists; only the payment provider failed. Let the customer retry later.
            logger.LogError(ex, "Could not start payment for order {OrderId}", orderId);
            this.NotifyError("The payment service is unavailable right now. Your order is saved; please try paying again shortly.");
        }

        return RedirectToAction("Details", "Orders", new { id = orderId });
    }

    private async Task<IActionResult> RenderCheckoutAsync(CheckoutForm form, CancellationToken ct)
    {
        var summary = await checkout.GetSummaryAsync(User.GetUserId(), form.ShippingMethodId, form.CouponCode, ct);
        if (summary.Cart.IsEmpty)
        {
            this.NotifyError("Your cart is empty.");
            return RedirectToAction("Index", "Cart");
        }

        form.ShippingMethodId = summary.SelectedShippingMethodId;
        if (summary.CouponError is not null)
            ModelState.AddModelError($"{nameof(CheckoutViewModel.Form)}.{nameof(CheckoutForm.CouponCode)}", summary.CouponError);

        return View("Index", new CheckoutViewModel
        {
            Summary = summary,
            Form = form,
            PaymentProvider = checkout.PaymentProviderName,
            IsTestMode = checkout.IsPaymentTestMode
        });
    }
}
