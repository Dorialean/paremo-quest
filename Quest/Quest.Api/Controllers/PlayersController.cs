using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Contracts.Responses;
using Quest.Domain.Exceptions;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class PlayersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAccrualService _accrualService;

    public PlayersController(IUserService userService, IAccrualService accrualService)
    {
        _userService = userService;
        _accrualService = accrualService;
    }

    [HttpGet(ApiEndpoints.Players.Me)]
    [ProducesResponseType<PlayerResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = 0; // TODO: берём из CurrentUser после авторизации.
        var user = await _userService.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quest.Dal.Contexts.Quest.Entities.User), userId);

        var accruals = await _accrualService.GetForUserAsync(user.Id, cancellationToken);
        return Ok(user.ToPlayerResponse(accruals));
    }
}