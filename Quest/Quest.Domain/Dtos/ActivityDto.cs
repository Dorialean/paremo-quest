namespace Quest.Domain.Dtos;

public sealed record ActivityDto(
    int Id,
    int ZoneId,
    int ActivityTypeId,
    string Name,
    int Points,
    bool Enabled,
    string? QrToken);