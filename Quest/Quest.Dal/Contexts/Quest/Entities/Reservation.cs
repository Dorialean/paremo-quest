namespace Quest.Dal.Contexts.Quest.Entities;

public enum ReservationStatus
{
    Active = 0,
    Expired = 1,
    Completed = 2,
    Cancelled = 3
}

public class Reservation
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int DailyStockId { get; set; }

    public DailyStock DailyStock { get; set; } = null!;

    /// <summary>Уникальный код брони (QR).</summary>
    public required string BookingCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Active;

    /// <summary>Дата брони по Москве (только дата).</summary>
    public DateOnly MoscowDate { get; set; }

    public DateTime? CancelledAt { get; set; }

    public int? CancelledByUserId { get; set; }

    public string? CancellationReason { get; set; }

    public Issuance? Issuance { get; set; }
}