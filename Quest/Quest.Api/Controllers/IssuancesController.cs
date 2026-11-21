using Microsoft.AspNetCore.Mvc;
using Quest.Contracts.Requests;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class IssuancesController(IIssuanceService issuanceService) : ControllerBase
{
    [HttpPost(ApiEndpoints.Issuances.Scan)]
    [ProducesResponseType<IssueScanResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Scan(
        [FromBody] IssueScanRequest request,
        CancellationToken cancellationToken)
    {
        var staffUserId = 0; // TODO: из CurrentUser (роль «Сотрудник выдачи»).
        var outcome = await issuanceService.ScanAsync(staffUserId, request.BookingCode, cancellationToken);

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
        var outcome = await issuanceService.ConfirmAsync(staffUserId, request.BookingCode, cancellationToken);

        return Ok(new IssueConfirmResponse(outcome.Success, outcome.Message, outcome.ProductId, outcome.ProductName));
    }

    [HttpPost(ApiEndpoints.Issuances.Cancel)]
    public async Task<IActionResult> Cancel(
        [FromBody] IssueCancelRequest request,
        CancellationToken cancellationToken)
    {
        var staffUserId = 0; // TODO: из CurrentUser.
        await issuanceService.ConfirmCancelAsync(staffUserId, request.BookingCode, request.Reason, cancellationToken);
        return Ok();
    }
}