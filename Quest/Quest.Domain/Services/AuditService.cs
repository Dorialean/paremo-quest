using System.Text.Json;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public sealed class AuditService(QuestContext context, IClock clock) : IAuditService
{
    public void Add(int actorUserId, string action, string entityType, int entityId, object? oldValue, object? newValue, string? reason)
    {
        context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValue = Serialize(oldValue),
            NewValue = Serialize(newValue),
            Reason = reason,
            CreatedAt = clock.UtcNow,
            MoscowDate = clock.MoscowToday
        });
    }

    private static string? Serialize(object? value)
    {
        if (value is null)
        {
            return null;
        }

        return value is string s ? s : JsonSerializer.Serialize(value);
    }
}