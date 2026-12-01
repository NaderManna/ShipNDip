namespace ShipNDip.Domain.Common;

/// <summary>
/// The store trades in Jordanian Dinars (JOD). 1 JOD = 1000 fils, so amounts use 3 decimal places.
/// </summary>
public static class Money
{
    public const string CurrencyCode = "JOD";
    public const int DecimalPlaces = 3;

    public static decimal Round(decimal amount) =>
        Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);
}
