namespace Quest.Dal.Contexts.Quest.Entities;

public class User
{
    public int Id { get; set; }

    public long VkId { get; set; }

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public int Balance { get; set; }

    public bool PrizeIssued { get; set; }

    public List<UserToRole> UsersToRoles { get; set; } = [];

    public List<Accrual> Accruals { get; set; } = [];

    public List<Reservation> Reservations { get; set; } = [];

    public List<Issuance> Issuances { get; set; } = [];

    public StaffProfile? StaffProfile { get; set; }

    /// <summary>Корректировки баланса игрока.</summary>
    public List<BalanceAdjustment> BalanceAdjustments { get; set; } = [];

    /// <summary>Корректировки, выполненные этим пользователем (как администратором).</summary>
    public List<BalanceAdjustment> BalanceAdjustmentsMade { get; set; } = [];
}
