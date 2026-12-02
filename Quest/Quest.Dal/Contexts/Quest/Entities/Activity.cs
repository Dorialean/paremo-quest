namespace Quest.Dal.Contexts.Quest.Entities;

public class Activity
{
    public int Id { get; set; }

    public int ZoneId { get; set; }

    public Zone Zone { get; set; } = null!;

    public int ActivityTypeId { get; set; }

    public ActivityType ActivityType { get; set; } = null!;

    public required string Name { get; set; }

    /// <summary>Краткое описание задания для игрока (необязательно).</summary>
    public string? Description { get; set; }

    public int Points { get; set; }

    public bool Enabled { get; set; } = true;

    /// <summary>Ключ взаимоисключающей группы активностей (засчитывается только одна из группы).</summary>
    public string? ExclusiveGroupKey { get; set; }

    public List<QrCode> QrCodes { get; set; } = [];

    public List<Accrual> Accruals { get; set; } = [];
}