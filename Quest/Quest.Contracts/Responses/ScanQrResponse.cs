namespace Quest.Contracts.Responses;

public enum ScanQrStatus
{
    Awarded,
    AlreadyCompleted,
    AttemptAlreadyRecorded,
    PurchaseLimitReached,
    QrUnavailable,
    ActivityUnavailable
}

public sealed record ScanQrResponse(
    bool Success,
    ScanQrStatus Status,
    string Message,
    int PointsAwarded,
    int NewBalance,
    int? ActivityId,
    string? ActivityName);