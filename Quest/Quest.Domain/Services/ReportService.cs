using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;

namespace Quest.Domain.Services;

public sealed class ReportService : IReportService
{
    private readonly QuestContext _context;
    private readonly IClock _clock;

    public ReportService(QuestContext context, IClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<IReadOnlyList<DailyAccrualRow>> GetDailyAccrualsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _context.Accruals
            .AsNoTracking()
            .GroupBy(a => DateOnly.FromDateTime(a.CreatedAt))
            .OrderBy(g => g.Key)
            .Select(g => new DailyAccrualRow(g.Key, g.Count(), g.Sum(a => a.Points)))
            .ToListAsync(cancellationToken);

        return rows;
    }

    public async Task<IReadOnlyList<ScanStatsRow>> GetScanStatsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _context.Accruals
            .AsNoTracking()
            .Include(a => a.Activity)
            .ThenInclude(a => a.Zone)
            .GroupBy(a => a.ActivityId)
            .Select(g => new ScanStatsRow(
                g.Key,
                g.First().Activity.Name,
                g.First().Activity.ZoneId,
                g.First().Activity.Zone.Name,
                g.Count()))
            .ToListAsync(cancellationToken);

        return rows;
    }

    public async Task<IReadOnlyList<StockRow>> GetStockReportAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _context.DailyStocks
            .AsNoTracking()
            .Include(d => d.Product)
            .OrderBy(d => d.Date)
            .ThenBy(d => d.ProductId)
            .Select(d => new StockRow(
                d.ProductId,
                d.Product.Name,
                d.Date,
                d.Quota,
                d.Reserved,
                d.Issued))
            .ToListAsync(cancellationToken);

        return rows;
    }
}