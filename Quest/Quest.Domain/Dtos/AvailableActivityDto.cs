namespace Quest.Domain.Dtos;

/// <summary>Активное задание, доступное пользователю (без уже засчитанных).</summary>
public sealed record AvailableActivityDto(
    int Id,
    string Name,
    string? Description,
    string? Location,
    int Points,
    string ActivityTypeCode,
    string? LinkUrl);
