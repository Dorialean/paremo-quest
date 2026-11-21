namespace Quest.Dal.Contexts.Quest.Entities;

public enum StaffStatus
{
    Active = 0,
    Blocked = 1
}

public sealed class StaffProfile
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public StaffStatus Status { get; set; } = StaffStatus.Active;
    public int? ZoneId { get; set; }
    public Zone? Zone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSeenAt { get; set; }
}