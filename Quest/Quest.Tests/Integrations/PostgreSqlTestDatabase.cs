using Microsoft.EntityFrameworkCore;
using Npgsql;
using Quest.Dal.Contexts.Quest;

namespace Quest.Tests.Integrations;

/// <summary>
/// Harness для PostgreSQL интеграционных/конкурентных тестов.
/// Позволяет открывать НЕСКОЛЬКО независимых <see cref="QuestContext"/> с одинаковой строкой подключения
/// (по новой на вызов), чтобы симулировать реальный параллелизм через отдельные соединения/транзакции.
///
/// Строка подключения:
///  - если задана переменная окружения <c>TESTS_CONNECTION</c> — используется она (может быть инициализирована .runsettings);
///  - иначе используется локальный Postgres по умолчанию.
///
/// Если локальный Postgres недоступен, <see cref="InitializeAsync"/> корректно «пропускает» тест
/// (throws <see cref="Xunit.SkipException"/>), так что сборка остаётся зелёной без СУБД.
/// </summary>
public sealed class PostgreSqlTestDatabase
{
    public const string ConnectionEnvVar = "TESTS_CONNECTION";
    public const string DefaultConnection = "Host=localhost;Database=paremo_quest_tests;Username=postgres;Password=postgres";

    public static bool IsConnectionConfigured { get; }

    static PostgreSqlTestDatabase()
    {
        IsConnectionConfigured = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionEnvVar));
    }

    public PostgreSqlTestDatabase()
    {
        var configured = Environment.GetEnvironmentVariable(ConnectionEnvVar);
        ConnectionString = string.IsNullOrWhiteSpace(configured) ? DefaultConnection : configured;
    }

    public string ConnectionString { get; }

    /// <summary>Создаёт НОВЫЙ <see cref="QuestContext"/> с той же строкой подключения.</summary>
    public QuestContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<QuestContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new QuestContext(options);
    }

    /// <summary>Проверяет доступность соединения; при недоступном Postgres бросает <see cref="Xunit.SkipException"/>.</summary>
    public async Task EnsureAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            await using var conn = new NpgsqlConnection(ConnectionString);
            await conn.OpenAsync(ct);
        }
        catch (Exception ex)
        {
            throw new Xunit.SkipException(
                $"PostgreSQL недоступен ({ConnectionString}). Задайте {ConnectionEnvVar} для запуска интеграционных тестов. ({ex.Message})");
        }
    }

    /// <summary>
    /// Убеждается, что база существует и к ней применены миграции. По умолчанию полностью очищает схему
    /// (<c>EnsureDeleted + Migrate</c>) для детерминированного чистого состояния на каждый тестовый класс.
    /// </summary>
    public async Task InitializeAsync(bool recreateSchema = true, CancellationToken ct = default)
    {
        await EnsureAvailableAsync(ct);
        await using var context = CreateContext();

        if (recreateSchema)
        {
            await context.Database.EnsureDeletedAsync(ct);
        }

        await context.Database.MigrateAsync(ct);
    }
}