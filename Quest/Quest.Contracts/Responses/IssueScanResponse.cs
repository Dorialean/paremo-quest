namespace Quest.Contracts.Responses;

public sealed record IssueScanResponse(
    bool Valid,
    string Message,
    int? ProductId,
    string? ProductName,
    string? PhotoUrl,
    DateTime? ExpiresAt);