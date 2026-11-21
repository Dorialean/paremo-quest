namespace Quest.Contracts.Responses;

public sealed record RegisterResponse(
    int UserId,
    long VkUserId,
    int Balance,
    bool IsNewUser,
    DateTime RegisteredAt);