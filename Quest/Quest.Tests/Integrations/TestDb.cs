namespace Quest.Tests.Integrations;

/// <summary>
/// Точка входа для PostgreSQL-интеграционных тестов.
/// Реальная реализация — <see cref="PostgreSqlTestDatabase"/> (много context'ов, переопределение строки
/// подключения через env var <c>TESTS_CONNECTION</c>, применение миграций, поддержка graceful skip).
/// </summary>
public static class TestDb
{
    /// <summary>Ссылка на каноничную переменную окружения строки подключения.</summary>
    public const string ConnectionEnvVar = PostgreSqlTestDatabase.ConnectionEnvVar;

    /// <summary>Создаёт новый экземпляр harness'а.</summary>
    public static PostgreSqlTestDatabase Create() => new();

    /// <summary>True, если переменная окружения строки подключения задана.</summary>
    public static bool IsConnectionConfigured => PostgreSqlTestDatabase.IsConnectionConfigured;
}