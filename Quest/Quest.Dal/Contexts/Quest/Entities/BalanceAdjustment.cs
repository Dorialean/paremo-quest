namespace Quest.Dal.Contexts.Quest.Entities;

public sealed class BalanceAdjustment
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    /// <summary>Знаковое изменение баланса (может быть отрицательным).</summary>
    public int Delta { get; set; }

    /// <summary>Баланс пользователя до корректировки.</summary>
    public int BalanceBefore { get; set; }

    /// <summary>Баланс пользователя после корректировки.</summary>
    public int BalanceAfter { get; set; }

    public string Reason { get; set; } = string.Empty;

    /// <summary>Администратор, выполнивший корректировку.</summary>
    public int AdjustedByUserId { get; set; }

    public User AdjustedByUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    /// <summary>Дата корректировки по Москве (только дата).</summary>
    public DateOnly MoscowDate { get; set; }
}