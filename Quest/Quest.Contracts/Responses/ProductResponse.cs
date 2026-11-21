namespace Quest.Contracts.Responses;

public enum ProductAvailability
{
    Available,
    InsufficientPoints,
    OutOfStock,
    ActiveReservationExists,
    PrizeAlreadyIssued,
    Disabled
}

public sealed record ProductResponse(
    int Id,
    string Name,
    string? PhotoUrl,
    string Sku,
    string Category,
    int RequiredLevel,
    ProductAvailability Availability);