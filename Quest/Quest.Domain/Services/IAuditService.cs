namespace Quest.Domain.Services;

public interface IAuditService
{
    /// <summary>Регистрирует событие аудита в DbContext (без сохранения — вызывающий сохраняет в своей транзакции).</summary>
    void Add(int actorUserId, string action, string entityType, int entityId, object? oldValue, object? newValue, string? reason);
}