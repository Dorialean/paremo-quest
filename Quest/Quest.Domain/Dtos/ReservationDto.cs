namespace Quest.Domain.Dtos;

public sealed record ReservationDto(
    int Id,
    int UserId,
    int DailyStockId,
    int ProductId,
    string ProductName,
    string BookingCode,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string Status);