using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public sealed class AuditService : IAuditService
{
    private readonly QuestContext _context;

    public AuditService(QuestContext context)
    {
        _context = context;
    }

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
        _context.AuditLogs.Add(new AuditLog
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

        await _context.SaveChangesAsync(cancellationToken);
    }
}