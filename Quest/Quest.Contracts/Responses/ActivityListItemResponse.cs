namespace Quest.Contracts.Responses;

/// <summary>
/// Активное задание, доступное игроку (ещё не выполнено).
/// Location — зона проведения; LinkUrl — внешняя ссылка, если задание
/// требует перехода (например, подписка на канал).
/// </summary>
public sealed record ActivityListItemResponse(
    int Id,
    string Name,
    string? Description,
    string? Location,
    int Points,
    string ActivityTypeCode,
    string? LinkUrl);
