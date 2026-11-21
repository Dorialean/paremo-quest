namespace Quest.Contracts.Responses;

public sealed record AccrualItemResponse(
    int ActivityId,
    string ActivityName,
    int Points,
    DateTime CreatedAt);

public sealed record PlayerResponse(
    int UserId,
    long VkUserId,
    int Balance,
    bool PrizeIssued,
    IReadOnlyList<AccrualItemResponse> Accruals);