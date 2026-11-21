namespace Quest.Dal.Contexts.Quest.Entities;

public class Accrual
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int ActivityId { get; set; }

    public Activity Activity { get; set; } = null!;

    public int QrCodeId { get; set; }

    public QrCode QrCode { get; set; } = null!;

    public int Points { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Уникальный ключ операции.</summary>
    public required string OperationKey { get; set; }

    /// <summary>Дата начисления по Москве (только дата).</summary>
    public DateOnly MoscowDate { get; set; }

    /// <summary>Ключ взаимоисключающей группы.</summary>
    public string? ExclusiveGroupKey { get; set; }
}