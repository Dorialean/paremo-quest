namespace Quest.Contracts.Responses;

public sealed record ProductResponse(
    int Id,
    string Name,
    string? PhotoUrl,
    string Sku,
    string Category,
    int RequiredLevel,
    bool IsAvailable);