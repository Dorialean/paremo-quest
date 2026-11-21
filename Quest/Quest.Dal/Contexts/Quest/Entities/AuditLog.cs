namespace Quest.Dal.Contexts.Quest.Entities;

public class AuditLog
{
    public int Id { get; set; }

    public int ActorUserId { get; set; }

    public required string Action { get; set; }

    public required string EntityType { get; set; }

    public int EntityId { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Дата события по Москве (только дата).</summary>
    public DateOnly MoscowDate { get; set; }
}