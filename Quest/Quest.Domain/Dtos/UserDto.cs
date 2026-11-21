namespace Quest.Domain.Dtos;

public sealed record UserDto(
    int Id,
    long VkId,
    DateTime RegisteredAt,
    int Balance,
    bool PrizeIssued);