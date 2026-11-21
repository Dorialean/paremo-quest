namespace Quest.Dal.Contexts.Quest.Entities;

public class ActivityType
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Стабильный код типа активности: single, claw, purchase, photo.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Совокупный предел баллов за все активности данного типа (например, покупки = 8).</summary>
    public int? MaxTotalPoints { get; set; }

    public List<Activity> Activities { get; set; } = [];
}