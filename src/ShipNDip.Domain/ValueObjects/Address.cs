using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.ValueObjects;

/// <summary>
/// A shipping address. Value object: it has no identity and is stored inside the Order row.
/// </summary>
public sealed class Address
{
    private Address() { }

    public Address(string fullName, string phoneNumber, string addressLine1, string? addressLine2,
        string city, string? postalCode, string country = "Jordan")
    {
        FullName = Guard.NotEmpty(fullName, nameof(FullName));
        PhoneNumber = Guard.NotEmpty(phoneNumber, nameof(PhoneNumber));
        AddressLine1 = Guard.NotEmpty(addressLine1, nameof(AddressLine1));
        AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim();
        City = Guard.NotEmpty(city, nameof(City));
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
        Country = Guard.NotEmpty(country, nameof(Country));
    }

    public string FullName { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string AddressLine1 { get; private set; } = string.Empty;
    public string? AddressLine2 { get; private set; }
    public string City { get; private set; } = string.Empty;
    public string? PostalCode { get; private set; }
    public string Country { get; private set; } = "Jordan";
}
