using Microsoft.AspNetCore.Mvc;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class ActivitiesController : ControllerBase
{
    private readonly IAccrualService _accrualService;
    private readonly QuestContext _context;

    public ActivitiesController(IAccrualService accrualService, QuestContext context)
    {
        _accrualService = accrualService;
        _context = context;
    }

    [HttpPost(ApiEndpoints.Activities.Scan)]
    [ProducesResponseType<ScanQrResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Scan(
        [FromBody] ScanQrRequest request,
        CancellationToken cancellationToken)
    {
        var userId = 0; // TODO: берём из CurrentUser.
        var result = await _accrualService.AccrueAsync(userId, request.QrToken, cancellationToken);

        return Ok(new ScanQrResponse(
            result.Success,
            result.Message,
            result.PointsAwarded,
            result.NewBalance,
            result.ActivityId,
            result.ActivityName));
    }

    /// <summary>Отдаёт view список активностей с QR-токенами для рендера QR-изображений (Фаза E).</summary>
    [HttpGet(ApiEndpoints.Activities.Available)]
    [ProducesResponseType<IReadOnlyList<ActivityQrResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Available(CancellationToken cancellationToken)
    {
        var rows = await _context.Activities
            .AsNoTracking()
            .Where(a => a.Enabled)
            .SelectMany(a => a.QrCodes, (a, q) => new ActivityQrResponse(
                a.Id,
                a.ZoneId,
                a.Name,
                a.Points,
                q.Token,
                q.Enabled,
                q.ExpiresAt))
            .ToListAsync(cancellationToken);

        return Ok(rows);
    }
}