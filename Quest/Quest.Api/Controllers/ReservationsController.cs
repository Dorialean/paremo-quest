using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Api.Security;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Player)]
public sealed class ReservationsController(IReservationService reservationService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost(ApiEndpoints.Reservations.Create)]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReservationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var reservation = await reservationService.CreateReservationAsync(userId, request.ProductId, cancellationToken);

        if (reservation is null || string.IsNullOrEmpty(reservation.BookingCode))
        {
            return BadRequest(new { error = "Не удалось создать бронь. Возможно, подарки на сегодня закончились." });
        }

        return Ok(reservation.ToResponse());
    }

    [HttpGet(ApiEndpoints.Reservations.Mine)]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var reservation = await reservationService.GetCurrentForUserAsync(userId, cancellationToken);

        if (reservation is null)
        {
            return NoContent();
        }

        return Ok(reservation.ToResponse());
    }
}