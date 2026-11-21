using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;
    private readonly IUserService _userService;

    public ReservationsController(IReservationService reservationService, IUserService userService)
    {
        _reservationService = reservationService;
        _userService = userService;
    }

    [HttpPost(ApiEndpoints.Reservations.Create)]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReservationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await CurrentUserIdAsync(cancellationToken);
        var reservation = await _reservationService.CreateReservationAsync(userId, request.ProductId, cancellationToken);

        if (reservation is null || string.IsNullOrEmpty(reservation.BookingCode))
        {
            return BadRequest(new { error = "Не удалось создать бронь. Возможно, подарки на сегодня закончились." });
        }

        return Ok(reservation.ToResponse());
    }

    [HttpGet(ApiEndpoints.Reservations.Mine)]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        // TODO: полная реализация — по текущему пользователю. Заглушка.
        return Ok();
    }

    private async Task<int> CurrentUserIdAsync(CancellationToken cancellationToken)
    {
        // TODO: заменить на получение из CurrentUser после настройки авторизации.
        var (user, _) = await _userService.GetOrCreateAsync(0, cancellationToken);
        return user.Id;
    }
}