namespace Quest.Dal.Contexts.Quest.Entities;

public class UserToRole
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;
}
