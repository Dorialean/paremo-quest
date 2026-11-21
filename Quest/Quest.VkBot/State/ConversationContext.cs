using System.Text.Json;

namespace Quest.VkBot.State;

/// <summary>Вспомогательный слой для сериализации/десериализации ContextJson диалога.
/// Хранит только промежуточные ID (код брони, id товара, даты, квоты и т.п.).
/// НИКОГДА не содержит PIN, токен доступа или секрет callback — это защищённый контракт слоя.</summary>
public static class ConversationContext
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Разбирает JSON-контекст в типизированную модель. Возвращает пустую модель при null/невалидном JSON.</summary>
    public static ContextModel Deserialize(string? json) =>
        (json is null
            ? null
            : JsonSerializer.Deserialize<ContextModel>(json, Options)) ?? new ContextModel();

    /// <summary>Сериализует модель в JSON-строку.</summary>
    public static string Serialize(ContextModel model) => JsonSerializer.Serialize(model, Options);
}

/// <summary>Строготипизированная модель промежуточного контекста диалога (см. <see cref="ConversationContext"/>).</summary>
public sealed class ContextModel
{
    public string? BookingCode { get; set; }
    public int? ProductId { get; set; }
    public string? ActivityIdText { get; set; }
    public int? NewQuota { get; set; }
    public long? StaffVkUserId { get; set; }
    public int? IssuanceId { get; set; }
    public long? PlayerVkUserId { get; set; }
    public int? BalanceDelta { get; set; }
    public string? PendingRoleAction { get; set; }
    public string? DateValue { get; set; }

    /// <summary>ISO-дата (yyyy-MM-dd) для операций по дате («Остатки», «Квота»).</summary>
    public DateOnly? Date
    {
        get => DateOnly.TryParse(DateValue, out var d) ? d : null;
        set => DateValue = value?.ToString("yyyy-MM-dd");
    }
}