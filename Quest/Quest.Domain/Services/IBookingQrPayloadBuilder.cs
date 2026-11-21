namespace Quest.Domain.Services;

/// <summary>Строит и разбирает QR-контент брони. Позволяет кодировать booking code как есть,
/// а также в виде ссылки или диалогового payload (используется API и ботом).</summary>
public interface IBookingQrPayloadBuilder
{
    /// <summary>Формирует отображаемый QR-контент для указанного booking code.</summary>
    string Build(string bookingCode);

    /// <summary>Извлекает чистый booking code из произвольного ввода (raw, ссылка, payload). Возвращает null, если не распознан.</summary>
    string? Parse(string input);
}

/// <summary>Соглашение о формате: <c>paremo-booking:<code></c> — простой префикс.</summary>
public sealed class BookingQrPayloadBuilder : IBookingQrPayloadBuilder
{
    public const string Prefix = "paremo-booking:";

    public string Build(string bookingCode) => $"{Prefix}{bookingCode}";

    public string? Parse(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var trimmed = input.Trim();
        if (trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed[Prefix.Length..].Trim();
        }

        // Прямой booking code (без префикса) тоже допустим.
        return trimmed;
    }
}