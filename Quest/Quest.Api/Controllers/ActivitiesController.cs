using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Security;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Dtos;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Player)]
public sealed class ActivitiesController(
    IAccrualService accrualService,
    IActivityService activityService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Активные задания, которые игрок ещё не выполнил.</summary>
    [HttpGet(ApiEndpoints.Activities.Available)]
    [ProducesResponseType<IReadOnlyList<ActivityListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailable(CancellationToken cancellationToken)
    {
        var activities = await activityService.GetAvailableForUserAsync(currentUser.UserId, cancellationToken);
        var result = activities.Select(ToResponse).ToList();
        return Ok(result);
    }

    private static ActivityListItemResponse ToResponse(AvailableActivityDto dto) =>
        new(dto.Id, dto.Name, dto.Description, dto.Location, dto.Points, dto.ActivityTypeCode, dto.LinkUrl);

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