using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class UserMapper
{
    public static RegisterResponse ToRegisterResponse(this UserDto dto, bool isNewUser) =>
        new(dto.Id, dto.VkId, dto.Balance, isNewUser, dto.RegisteredAt);

    public static PlayerResponse ToPlayerResponse(this UserDto user, IReadOnlyList<AccrualDto> accruals)
    {
        var items = accruals
            .Select(a => new AccrualItemResponse(a.ActivityId, string.Empty, a.Points, a.CreatedAt))
            .ToList();

        return new PlayerResponse(user.Id, user.VkId, user.Balance, user.PrizeIssued, items);
    }
}