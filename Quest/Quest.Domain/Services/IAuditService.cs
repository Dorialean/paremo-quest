namespace Quest.Domain.Services;

public interface IAuditService
{
    Task LogAsync(
        int actorUserId,
        string action,
        string entityType,
        int entityId,
        string? oldValue = null,
        string? newValue = null,
        string? reason = null,
        CancellationToken cancellationToken = default);
}