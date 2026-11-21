using Microsoft.AspNetCore.Mvc;
using Quest.Contracts.Requests;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class AdminController(
    IReportService reportService,
    IQrService qrService,
    IStockService stockService,
    IAuditService auditService,
    QuestContext context) : ControllerBase
{

    // TODO: все методы требуют роли «Администратор» (Authorize + проверка роли).

    [HttpGet(ApiEndpoints.Admin.ReportsAccruals)]
    public async Task<IActionResult> Accruals(CancellationToken cancellationToken) =>
        Ok(await reportService.GetDailyAccrualsAsync(cancellationToken));

    [HttpGet(ApiEndpoints.Admin.ReportsScans)]
    public async Task<IActionResult> Scans(CancellationToken cancellationToken) =>
        Ok(await reportService.GetScanStatsAsync(cancellationToken));

    [HttpGet(ApiEndpoints.Admin.ReportsStock)]
    public async Task<IActionResult> Stock(CancellationToken cancellationToken) =>
        Ok(await reportService.GetStockReportAsync(cancellationToken));

    [HttpPost(ApiEndpoints.Admin.RegisterQr)]
    public async Task<IActionResult> RegisterQr(int activityId, CancellationToken cancellationToken)
    {
        var token = await qrService.CreateActivityQrAsync(activityId, cancellationToken);
        return Ok(new { token });
    }

    [HttpPost(ApiEndpoints.Admin.SetDailyStock)]
    public async Task<IActionResult> SetDailyStock(int productId, [FromBody] SetDailyStockRequest request, CancellationToken cancellationToken)
    {
        var stock = await stockService.GetOrCreateDailyStockAsync(productId, request.Date, cancellationToken);
        stock.Quota = request.Quota;
        await context.SaveChangesAsync(cancellationToken);

        return Ok(new { productId, stock.Date, stock.Quota });
    }
}