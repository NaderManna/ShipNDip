namespace ShipNDip.Domain.Common;

/// <summary>
/// Small guard helpers that keep entity constructors and methods readable.
/// </summary>
public static class Guard
{
    public static string NotEmpty(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{name} is required.");
        return value.Trim();
    }

    public static decimal NotNegative(decimal value, string name)
    {
        if (value < 0)
            throw new DomainException($"{name} cannot be negative.");
        return value;
    }

    public static int NotNegative(int value, string name)
    {
        if (value < 0)
            throw new DomainException($"{name} cannot be negative.");
        return value;
    }

    public static int Positive(int value, string name)
    {
        if (value <= 0)
            throw new DomainException($"{name} must be greater than zero.");
        return value;
    }
}
