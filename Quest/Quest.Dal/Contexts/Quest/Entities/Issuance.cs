namespace Quest.Dal.Contexts.Quest.Entities;

public enum IssuanceStatus
{
    Issued = 0,
    Reversed = 1
}

public class Issuance
{
    public int Id { get; set; }

    public int ReservationId { get; set; }

    public Reservation Reservation { get; set; } = null!;

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    /// <summary>Сотрудник, подтвердивший выдачу.</summary>
    public int ConfirmedBy { get; set; }

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Дата выдачи по Москве (только дата).</summary>
    public DateOnly MoscowDate { get; set; }

    public IssuanceStatus Status { get; set; } = IssuanceStatus.Issued;

    public DateTime? ReversedAt { get; set; }

    public int? ReversedBy { get; set; }

    public string? ReversalReason { get; set; }
}