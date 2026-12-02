namespace Quest.Contracts.Responses;

public enum ProductAvailability
{
    Available,
    InsufficientPoints,
    OutOfStock,
    ActiveReservationExists,
    PrizeAlreadyIssued,
    Disabled,

    /// <summary>
    /// На сегодня квоты нет, но на будущие даты остатки заведены — выдача ещё
    /// не началась. Не путать с <see cref="OutOfStock"/> (квота на сегодня
    /// существует, но исчерпана). Новое значение добавлено В КОНЕЦ, чтобы не
    /// сдвинуть числовые значения существующих членов (их маппит фронтенд).
    /// </summary>
    NotStarted
}

public sealed record ProductResponse(
    int Id,
    string Name,
    string? PhotoUrl,
    string Sku,
    string Category,
    int RequiredLevel,
    ProductAvailability Availability,
    /// <summary>Галерея дизайнов (относительные пути). Пустой массив, если нет фото.</summary>
    IReadOnlyList<string> Images);