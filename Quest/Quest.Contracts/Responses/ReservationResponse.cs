namespace Quest.Contracts.Responses;

public sealed record ReservationResponse(
    int ReservationId,
    int ProductId,
    string ProductName,
    string BookingCode,
    DateTime ExpiresAt,
    string Status);