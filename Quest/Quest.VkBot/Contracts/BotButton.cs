using System.Text.Json.Serialization;

namespace Quest.VkBot.Contracts;

/// <summary>Одна кнопка inline-клавиатуры бота. Сериализуется в формат VK <c>action</c>.</summary>
public sealed class BotButton
{
    /// <summary>Тип действия: "text" (текущий), в дальнейшем "callback" / "message".</summary>
    public string Type { get; set; } = "text";

    /// <summary>Текст кнопки.</summary>
    public string Label { get; set; } = "";

    /// <summary>JSON-строка payload. Всегда присутствует; маршрутизация ведётся именно по нему, а не по тексту.</summary>
    public string Payload { get; set; } = "{}";

    public BotButton()
    {
    }

    public BotButton(string label, object payloadObject)
    {
        Label = label;
        Payload = System.Text.Json.JsonSerializer.Serialize(payloadObject);
    }
}

/// <summary>DTO действия кнопки клавиатуры VK (сериализуется как объект <c>action</c>).</summary>
public sealed class BotButtonAction
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("payload")]
    public string Payload { get; set; } = "{}";
}

/// <summary>DTO кнопки клавиатуры VK (контейнер с полем <c>action</c>).</summary>
public sealed class BotButtonRow
{
    [JsonPropertyName("action")]
    public BotButtonAction Action { get; set; } = new();
}