using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class UserMapper
{
    public static PlayerResponse ToPlayerResponse(this UserDto user, IReadOnlyList<AccrualDto> accruals)
    {
        var items = accruals
            .Select(a => new AccrualItemResponse(a.ActivityId, a.ActivityName, a.Points, a.CreatedAt))
            .ToList();

        return new PlayerResponse(user.Id, user.VkId, user.Balance, user.PrizeIssued, items);
    }
}