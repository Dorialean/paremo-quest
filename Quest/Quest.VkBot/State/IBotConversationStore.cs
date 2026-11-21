using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.VkBot.State;

/// <summary>Хранилище диалогового состояния бота по каждому пользователю VK.</summary>
public interface IBotConversationStore
{
    /// <summary>Загружает текущее состояние разговора (null, если разговора ещё не было).</summary>
    Task<BotConversation?> GetAsync(long vkUserId, CancellationToken ct);

    /// <summary>Сохраняет (создаёт/обновляет) состояние разговора, устанавливая UpdatedAt.</summary>
    Task SetAsync(BotConversation conv, CancellationToken ct);

    /// <summary>Upsert состояния разговора: создаёт запись или обновляет состояние и контекст.</summary>
    Task SetStateAsync(long vkUserId, BotConversationState state, string? contextJson, CancellationToken ct);
}