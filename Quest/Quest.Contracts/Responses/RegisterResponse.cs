namespace Quest.Contracts.Responses;

public sealed record RegisterResponse(
    string AccessToken,
    DateTime ExpiresAt,
    int UserId,
    long VkUserId,
    int Balance,
    bool IsNewUser,
    DateTime RegisteredAt);