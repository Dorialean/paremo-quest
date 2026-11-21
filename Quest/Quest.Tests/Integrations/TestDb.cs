using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Testcontainers.PostgreSql;

namespace Quest.Tests.Integrations;

/// <summary>Создаёт реальный PostgreSQL-контейнер и возвращает QuestContext с применёнными миграциями.</summary>
public static class TestDb
{
    public static async Task<(QuestContext Context, PostgreSqlContainer Container)> CreateAsync()
    {
        var container = new PostgreSqlBuilder()
            .WithDatabase("paremo_quest_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await container.StartAsync();

        var options = new DbContextOptionsBuilder<QuestContext>()
            .UseNpgsql(container.GetConnectionString())
            .Options;

        var context = new QuestContext(options);
        await context.Database.MigrateAsync();

        return (context, container);
    }
}