namespace ShipNDip.Application.Common.Interfaces;

/// <param name="SuccessUrl">May contain the placeholder {CHECKOUT_SESSION_ID}, replaced by the gateway.</param>
public sealed record PaymentRequest(
    int OrderId,
    string OrderNumber,
    decimal Amount,
    string Currency,
    string CustomerEmail,
    string SuccessUrl,
    string CancelUrl);

public sealed record PaymentSession(string SessionId, string RedirectUrl);

public sealed record PaymentVerification(bool IsPaid, int? OrderId, string? PaymentReference);

/// <summary>
/// A payment provider. The checkout logic only knows this interface, so the provider
/// (Stripe, a local Jordanian gateway, or the built-in test gateway) can be swapped freely.
/// </summary>
public interface IPaymentGateway
{
    string DisplayName { get; }
    bool IsTestMode { get; }

    Task<PaymentSession> CreateSessionAsync(PaymentRequest request, CancellationToken ct = default);
    Task<PaymentVerification> VerifyAsync(string sessionId, CancellationToken ct = default);
}
