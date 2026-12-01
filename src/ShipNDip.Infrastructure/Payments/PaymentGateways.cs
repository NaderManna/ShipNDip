using Microsoft.Extensions.Options;
using ShipNDip.Application.Common.Interfaces;
using Stripe;
using Stripe.Checkout;

namespace ShipNDip.Infrastructure.Payments;

public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    /// <summary>Stripe secret key (sk_test_...). When empty, the built-in test gateway is used instead.</summary>
    public string? StripeSecretKey { get; set; }

    /// <summary>Page that simulates a card payment when the test gateway is active.</summary>
    public string TestPaymentPagePath { get; set; } = "/checkout/test-payment";

    public bool UseStripe => !string.IsNullOrWhiteSpace(StripeSecretKey);
}

/// <summary>
/// A safe stand-in for a real payment provider. It sends the customer to a simulated
/// card page inside ShipNDip, so the full checkout can be demonstrated without any keys.
/// </summary>
public sealed class TestPaymentGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private const string Prefix = "test_";

    public string DisplayName => "Test payments";
    public bool IsTestMode => true;

    public Task<PaymentSession> CreateSessionAsync(PaymentRequest request, CancellationToken ct = default)
    {
        var sessionId = $"{Prefix}{Guid.NewGuid():N}";
        var url = $"{options.Value.TestPaymentPagePath}?orderId={request.OrderId}&sessionId={sessionId}";
        return Task.FromResult(new PaymentSession(sessionId, url));
    }

    public Task<PaymentVerification> VerifyAsync(string sessionId, CancellationToken ct = default) =>
        Task.FromResult(new PaymentVerification(sessionId.StartsWith(Prefix, StringComparison.Ordinal), null, sessionId));
}

/// <summary>Stripe Checkout integration (hosted payment page).</summary>
public sealed class StripePaymentGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly StripeClient _client = new(options.Value.StripeSecretKey);

    public string DisplayName => "Stripe";
    public bool IsTestMode => options.Value.StripeSecretKey?.StartsWith("sk_test_", StringComparison.Ordinal) == true;

    public async Task<PaymentSession> CreateSessionAsync(PaymentRequest request, CancellationToken ct = default)
    {
        var sessionOptions = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            CustomerEmail = request.CustomerEmail,
            ClientReferenceId = request.OrderId.ToString(),
            Metadata = new Dictionary<string, string> { ["order_number"] = request.OrderNumber },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = request.Currency.ToLowerInvariant(),
                        UnitAmount = ToStripeAmount(request.Amount),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"ShipNDip order {request.OrderNumber}"
                        }
                    }
                }
            ]
        };

        var session = await new SessionService(_client).CreateAsync(sessionOptions, cancellationToken: ct);
        return new PaymentSession(session.Id, session.Url);
    }

    public async Task<PaymentVerification> VerifyAsync(string sessionId, CancellationToken ct = default)
    {
        var session = await new SessionService(_client).GetAsync(sessionId, cancellationToken: ct);
        var orderId = int.TryParse(session.ClientReferenceId, out var id) ? id : (int?)null;
        return new PaymentVerification(session.PaymentStatus == "paid", orderId, session.PaymentIntentId ?? session.Id);
    }

    /// <summary>
    /// JOD has 3 decimals, so Stripe expects the amount in fils. For 3-decimal currencies
    /// Stripe also requires the last digit to be 0, so the amount is rounded to the nearest 10 fils.
    /// </summary>
    private static long ToStripeAmount(decimal amount)
    {
        var fils = (long)Math.Round(amount * 1000m, MidpointRounding.AwayFromZero);
        return (long)Math.Round(fils / 10m, MidpointRounding.AwayFromZero) * 10;
    }
}
