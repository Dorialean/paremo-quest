using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Quest.Dal.Contexts.Quest;

/// <summary>Фабрика для дизайн-тайм инструментов EF Core (генерация миграций).</summary>
public sealed class QuestContextFactory : IDesignTimeDbContextFactory<QuestContext>
{
    public QuestContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<QuestContext>()
            .UseNpgsql("Host=localhost;Database=quest;Username=postgres;Password=postgres")
            .Options;

        return new QuestContext(options);
    }
}