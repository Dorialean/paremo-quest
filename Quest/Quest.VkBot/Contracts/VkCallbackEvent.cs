using System.Text.Json;

namespace Quest.VkBot.Contracts;

/// <summary>POCO-модель события VK Callback API. Объект callback может быть произвольным, поэтому
/// держим его в гибкой форме (JsonElement + raw payload), а разбор — на стороне обработчика.</summary>
public sealed class VkCallbackEvent
{
    /// <summary>Опции де/сериализации VK Callback API: VK присылает поля в snake_case
    /// (type, group_id, event_id, secret, object). Без этого маппинга поля остаются null.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Тип события, например "confirmation", "message_new".</summary>
    public string? Type { get; set; }

    /// <summary>Идентификатор группы, к которой относится событие.</summary>
    public long? GroupId { get; set; }

    /// <summary>Идентификатор события (используется для дедупликации повторных доставок).</summary>
    public string? EventId { get; set; }

    /// <summary>Секрет сообщества для проверки источника события.</summary>
    public string? Secret { get; set; }

    /// <summary>Аргументы события в виде десериализованного JSON-объекта.</summary>
    public JsonElement? Object { get; set; }

    /// <summary>Серийлизованный JSON события целиком (для отладки и хранения в inbox).</summary>
    public string? PayloadJson { get; set; }
}