using Microsoft.AspNetCore.Mvc;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class IssuancesController : ControllerBase
{
    private readonly IIssuanceService _issuanceService;

    public IssuancesController(IIssuanceService issuanceService)
    {
        _issuanceService = issuanceService;
    }

    [HttpPost(ApiEndpoints.Issuances.Scan)]
    [ProducesResponseType<IssueScanResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Scan(
        [FromBody] IssueScanRequest request,
        CancellationToken cancellationToken)
    {
        var staffUserId = 0; // TODO: из CurrentUser (роль «Сотрудник выдачи»).
        var outcome = await _issuanceService.ScanAsync(staffUserId, request.BookingCode, cancellationToken);

        return Ok(new IssueScanResponse(
            outcome.Valid,
            outcome.Message,
            outcome.ProductId,
            outcome.ProductName,
            outcome.PhotoUrl,
            outcome.ExpiresAt));
    }

    [HttpPost(ApiEndpoints.Issuances.Confirm)]
    [ProducesResponseType<IssueConfirmResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirm(
        [FromBody] IssueConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var staffUserId = 0; // TODO: из CurrentUser.
        var outcome = await _issuanceService.ConfirmAsync(staffUserId, request.BookingCode, cancellationToken);

        return Ok(new IssueConfirmResponse(outcome.Success, outcome.Message, outcome.ProductId, outcome.ProductName));
    }

    [HttpPost(ApiEndpoints.Issuances.Cancel)]
    public async Task<IActionResult> Cancel(
        [FromBody] IssueCancelRequest request,
        CancellationToken cancellationToken)
    {
        var staffUserId = 0; // TODO: из CurrentUser.
        await _issuanceService.ConfirmCancelAsync(staffUserId, request.BookingCode, request.Reason, cancellationToken);
        return Ok();
    }
}