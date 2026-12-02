using System.Text.Json;
using System.Text.Json.Serialization;

namespace Quest.VkBot.Contracts;

/// <summary>Inline-клавиатура бота. Сериализуется в JSON-формат VK для <c>messages.send</c>.
/// Формат VK: <c>{ "inline": true, "buttons": [[{ "action": { "type": "text", "label": "...", "payload": "..." } }]] }</c>.
/// Важно: каждая кнопка обязана быть обёрнута в объект <c>action</c> — иначе VK вернёт
/// "Keyboard format is invalid: button has invalid action".</summary>
public sealed class BotKeyboard
{
    private readonly List<List<BotButtonRow>> _rows = new();

    [JsonPropertyName("one_time")]
    public bool OneTime { get; set; }

    [JsonPropertyName("inline")]
    public bool Inline { get; set; } = true;

    [JsonPropertyName("buttons")]
    public List<List<BotButtonRow>> Buttons => _rows;

    /// <summary>Добавляет ряд кнопок на клавиатуру.</summary>
    public BotKeyboard AddRow(IEnumerable<BotButton> buttons)
    {
        _rows.Add(buttons.Select(ToRow).ToList());
        return this;
    }

    /// <summary>Добавляет одиночную кнопку как отдельный ряд.</summary>
    public BotKeyboard AddButton(BotButton button) => AddRow(new[] { button });

    /// <summary>Производит JSON-строку keyboard для передачи в VK API.</summary>
    public string ToJson() => JsonSerializer.Serialize(this);

    private static BotButtonRow ToRow(BotButton button) => new()
    {
        Action = new BotButtonAction
        {
            Type = string.IsNullOrWhiteSpace(button.Type) ? "text" : button.Type,
            Label = button.Label,
            Payload = string.IsNullOrWhiteSpace(button.Payload) ? "{}" : button.Payload
        }
    };
}
