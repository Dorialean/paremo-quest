using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public sealed class AuditService(QuestContext context) : IAuditService
{
    public async Task LogAsync(
        int actorUserId,
        string action,
        string entityType,
        int entityId,
        string? oldValue = null,
        string? newValue = null,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValue = oldValue,
            NewValue = newValue,
            Reason = reason,
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync(cancellationToken);
    }
}