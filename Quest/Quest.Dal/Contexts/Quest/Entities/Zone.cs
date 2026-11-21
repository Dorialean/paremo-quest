namespace Quest.Dal.Contexts.Quest.Entities;

public class Zone
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int Order { get; set; }

    public List<Activity> Activities { get; set; } = [];

    public List<StaffProfile> StaffProfiles { get; set; } = [];
}