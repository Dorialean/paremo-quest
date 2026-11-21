using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest;

public class QuestContext(DbContextOptions<QuestContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserToRole> UsersToRoles => Set<UserToRole>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<ActivityType> ActivityTypes => Set<ActivityType>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<QrCode> QrCodes => Set<QrCode>();
    public DbSet<Accrual> Accruals => Set<Accrual>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<DailyStock> DailyStocks => Set<DailyStock>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Issuance> Issuances => Set<Issuance>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<StaffProfile> StaffProfiles => Set<StaffProfile>();
    public DbSet<BotConversation> BotConversations => Set<BotConversation>();
    public DbSet<VkBotInboxEvent> VkBotInboxEvents => Set<VkBotInboxEvent>();
    public DbSet<BalanceAdjustment> BalanceAdjustments => Set<BalanceAdjustment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuestContext).Assembly);
    }
}
