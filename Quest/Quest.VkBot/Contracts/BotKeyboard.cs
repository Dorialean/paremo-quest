using System.Text.Json;
using System.Text.Json.Serialization;

namespace Quest.VkBot.Contracts;

/// <summary>Inline-клавиатура бота. Сериализуется в JSON-формат VK для <c>messages.send</c>.</summary>
public sealed class BotKeyboard
{
    private readonly List<List<BotButton>> _rows = new();

    [JsonPropertyName("one_time")]
    public bool OneTime { get; set; }

    [JsonPropertyName("inline")]
    public bool Inline { get; set; } = true;

    [JsonPropertyName("buttons")]
    public List<List<BotButton>> Buttons => _rows;

    /// <summary>Добавляет ряд кнопок на клавиатуру.</summary>
    public BotKeyboard AddRow(IEnumerable<BotButton> buttons)
    {
        _rows.Add(buttons.ToList());
        return this;
    }

    /// <summary>Добавляет одиночную кнопку как отдельный ряд.</summary>
    public BotKeyboard AddButton(BotButton button) => AddRow(new[] { button });

    /// <summary>Производит JSON-строку keyboard для передачи в VK API.</summary>
    public string ToJson() => JsonSerializer.Serialize(this);
}