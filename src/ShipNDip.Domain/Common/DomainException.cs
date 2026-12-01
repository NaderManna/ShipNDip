namespace ShipNDip.Domain.Common;

/// <summary>
/// Thrown when a business rule inside the domain model is violated
/// (for example, removing more stock than is available).
/// </summary>
public class DomainException(string message) : Exception(message);
