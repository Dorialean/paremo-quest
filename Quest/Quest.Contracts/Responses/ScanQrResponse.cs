namespace Quest.Contracts.Responses;

public sealed record ScanQrResponse(
    bool Success,
    string Message,
    int PointsAwarded,
    int NewBalance,
    int? ActivityId,
    string? ActivityName);