using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Api.Security;
using Quest.Contracts.Responses;
using Quest.Domain.Exceptions;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Player)]
public sealed class PlayersController(IUserService userService, IAccrualService accrualService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet(ApiEndpoints.Players.Me)]
    [ProducesResponseType<PlayerResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var user = await userService.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quest.Dal.Contexts.Quest.Entities.User), userId);

        var accruals = await accrualService.GetForUserAsync(user.Id, cancellationToken);
        return Ok(user.ToPlayerResponse(accruals));
    }
}