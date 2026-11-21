using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.VkBot.State;

/// <summary>Реализация <see cref="IBotConversationStore"/> на основе scoped <see cref="QuestContext"/>.</summary>
public sealed class BotConversationStore(QuestContext db) : IBotConversationStore
{
    public Task<BotConversation?> GetAsync(long vkUserId, CancellationToken ct) =>
        db.BotConversations.AsNoTracking().FirstOrDefaultAsync(c => c.VkUserId == vkUserId, ct);

    public async Task SetAsync(BotConversation conv, CancellationToken ct)
    {
        conv.UpdatedAt = DateTime.UtcNow;
        var existing = await db.BotConversations.FirstOrDefaultAsync(c => c.VkUserId == conv.VkUserId, ct);
        if (existing is null)
        {
            db.BotConversations.Add(conv);
        }
        else
        {
            existing.State = conv.State;
            existing.ContextJson = conv.ContextJson;
            existing.FailedPinAttempts = conv.FailedPinAttempts;
            existing.LockedUntil = conv.LockedUntil;
            existing.UpdatedAt = conv.UpdatedAt;
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task SetStateAsync(long vkUserId, BotConversationState state, string? contextJson, CancellationToken ct)
    {
        var existing = await db.BotConversations.FirstOrDefaultAsync(c => c.VkUserId == vkUserId, ct);
        var now = DateTime.UtcNow;
        if (existing is null)
        {
            db.BotConversations.Add(new BotConversation
            {
                VkUserId = vkUserId,
                State = state,
                ContextJson = contextJson,
                UpdatedAt = now
            });
        }
        else
        {
            existing.State = state;
            existing.ContextJson = contextJson;
            existing.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
    }
}