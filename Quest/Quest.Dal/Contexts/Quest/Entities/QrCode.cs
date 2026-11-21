namespace Quest.Dal.Contexts.Quest.Entities;

public class QrCode
{
    public int Id { get; set; }

    public int ActivityId { get; set; }

    public Activity Activity { get; set; } = null!;

    /// <summary>Непрозрачный токен/ссылка задания.</summary>
    public required string Token { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? RotationDate { get; set; }

    public bool Enabled { get; set; } = true;

    public List<Accrual> Accruals { get; set; } = [];
}