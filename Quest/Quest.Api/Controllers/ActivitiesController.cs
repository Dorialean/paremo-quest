using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Security;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Player)]
public sealed class ActivitiesController(IAccrualService accrualService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost(ApiEndpoints.Activities.Scan)]
    [ProducesResponseType<ScanQrResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Scan(
        [FromBody] ScanQrRequest request,
        CancellationToken cancellationToken)
    {
        var result = await accrualService.AccrueAsync(currentUser.UserId, request.QrToken, cancellationToken);

        return Ok(new ScanQrResponse(
            result.Success,
            result.Status,
            result.Message,
            result.PointsAwarded,
            result.NewBalance,
            result.ActivityId,
            result.ActivityName));
    }
}