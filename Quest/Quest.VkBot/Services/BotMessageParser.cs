using System.Text.Json;

namespace Quest.VkBot.Services;

/// <summary>Разбирает входящее сообщение из <c>VkCallbackEvent.Object</c> (структура message_new): 
/// пользователь, текст и payload кнопки. Навигация в боте ведётся строго по payload, не по тексту кнопки.</summary>
public static class BotMessageParser
{
    /// <summary>Извлекает id отправителя из объекта сообщения VK.</summary>
    public static long? GetSenderId(JsonElement? objectElement)
    {
        if (objectElement is not { } obj)
        {
            return null;
        }

        if (obj.TryGetProperty("message", out var message))
        {
            return TryGetInt64(message, "from_id");
        }

        // Некоторые события кладут отправителя на верхнем уровне object.
        return TryGetInt64(obj, "user_id") ?? TryGetInt64(obj, "from_id");
    }

    /// <summary>Извлекает текст сообщения.</summary>
    public static string? GetText(JsonElement? objectElement)
    {
        if (objectElement is not { } obj)
        {
            return null;
        }

        if (obj.TryGetProperty("message", out var message) && TryGetString(message, "text", out var text))
        {
            return text;
        }

        return obj.TryGetProperty("text", out var topText) ? topText.GetString() : null;
    }

    /// <summary>Извлекает payload кнопки (JSON-объект). Возвращает null, если payload отсутствует или пуст.</summary>
    public static JsonDocument? GetPayload(JsonElement? objectElement)
    {
        if (objectElement is not { } obj)
        {
            return null;
        }

        // Реальный VK кладёт payload в object.message.payload (message_new и message_reply).
        // Оставляем fallback на object.payload для совместимости с тестами/иными событиями.
        JsonElement payloadEl;
        if (obj.TryGetProperty("message", out var message)
            && message.TryGetProperty("payload", out var messagePayload))
        {
            payloadEl = messagePayload;
        }
        else if (obj.TryGetProperty("payload", out var directPayload))
        {
            payloadEl = directPayload;
        }
        else
        {
            return null;
        }

        if (payloadEl.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var payloadStr = payloadEl.GetString();
        if (string.IsNullOrWhiteSpace(payloadStr))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(payloadStr);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static long? TryGetInt64(JsonElement element, string property)
    {
        if (element.TryGetProperty(property, out var value) && value.TryGetInt64(out var result))
        {
            return result;
        }

        return null;
    }

    private static bool TryGetString(JsonElement element, string property, out string value)
    {
        value = string.Empty;
        if (element.TryGetProperty(property, out var el) && el.ValueKind == JsonValueKind.String)
        {
            value = el.GetString() ?? string.Empty;
            return true;
        }

        return false;
    }
}