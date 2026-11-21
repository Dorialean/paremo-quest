namespace Quest.Dal.Contexts.Quest.Entities;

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
}