using System.Security.Cryptography;
using ShipNDip.Application.Common.Interfaces;

namespace ShipNDip.Application.Features.Checkout;

public interface IOrderNumberGenerator
{
    string Generate();
}

/// <summary>Creates readable order numbers such as SND-261201-7K3QX.</summary>
public sealed class OrderNumberGenerator(IDateTimeProvider clock) : IOrderNumberGenerator
{
    // No 0/O or 1/I so customers can read the number out loud without confusion.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string Generate()
    {
        var suffix = string.Create(5, Alphabet, static (span, alphabet) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        });

        return $"SND-{clock.UtcNow:yyMMdd}-{suffix}";
    }
}
