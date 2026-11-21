using System.Text;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public sealed class ReportService(QuestContext context, IClock clock) : IReportService
{
    public async Task<IReadOnlyList<DailyAccrualRow>> GetDailyAccrualsAsync(CancellationToken cancellationToken = default)
    {
        // Группируем по сохранённой дате по Москве (MoscowDate) — она корректнее, чем UTC CreatedAt.
        var rows = await context.Accruals
            .AsNoTracking()
            .GroupBy(a => a.MoscowDate)
            .OrderBy(g => g.Key)
            .Select(g => new DailyAccrualRow(g.Key, g.Count(), g.Sum(a => a.Points)))
            .ToListAsync(cancellationToken);

        return rows;
    }

    public async Task<IReadOnlyList<ScanStatsRow>> GetScanStatsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await context.Accruals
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
        var rows = await context.DailyStocks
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

    public async Task<IReadOnlyList<ReportSummaryRow>> GetDailySummaryAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var registrations = await context.Users
            .AsNoTracking()
            .Where(u => clock.ToMoscowDate(u.RegisteredAt) == date)
            .CountAsync(cancellationToken);

        var accruals = await context.Accruals
            .AsNoTracking()
            .Where(a => a.MoscowDate == date)
            .CountAsync(cancellationToken);

        var issuances = await context.Issuances
            .AsNoTracking()
            .Where(i => i.MoscowDate == date)
            .CountAsync(cancellationToken);

        var reservations = await context.Reservations
            .AsNoTracking()
            .Where(r => r.MoscowDate == date)
            .CountAsync(cancellationToken);

        return [new ReportSummaryRow(date, registrations, accruals, issuances, reservations)];
    }

    public async Task<string> ExportAccrualsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var rows = await context.Accruals
            .AsNoTracking()
            .Include(a => a.Activity)
            .Include(a => a.User)
            .Where(a => a.MoscowDate >= from && a.MoscowDate <= to)
            .OrderBy(a => a.MoscowDate)
            .ThenBy(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.User.VkId,
                a.Activity.Name,
                a.Points,
                a.CreatedAt,
                a.MoscowDate
            })
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Id,VkUserId,ActivityName,Points,CreatedAt,MoscowDate");
        foreach (var r in rows)
        {
            csv.AppendJoin(',',
                r.Id,
                r.VkId,
                CsvEscape(r.Name),
                r.Points,
                r.CreatedAt,
                r.MoscowDate);
            csv.AppendLine();
        }

        return csv.ToString();
    }

    public async Task<string> ExportReservationsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var rows = await context.Reservations
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.DailyStock).ThenInclude(d => d.Product)
            .Where(r => r.MoscowDate >= from && r.MoscowDate <= to)
            .OrderBy(r => r.MoscowDate)
            .ThenBy(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.BookingCode,
                r.User.VkId,
                r.DailyStock.ProductId,
                r.DailyStock.Product.Name,
                r.Status,
                r.CreatedAt,
                r.MoscowDate
            })
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Id,BookingCode,VkUserId,ProductId,ProductName,Status,CreatedAt,MoscowDate");
        foreach (var r in rows)
        {
            csv.AppendJoin(',',
                r.Id,
                CsvEscape(r.BookingCode),
                r.VkId,
                r.ProductId,
                CsvEscape(r.Name),
                r.Status,
                r.CreatedAt,
                r.MoscowDate);
            csv.AppendLine();
        }

        return csv.ToString();
    }

    public async Task<string> ExportIssuancesCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var rows = await context.Issuances
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.Product)
            .Where(i => i.MoscowDate >= from && i.MoscowDate <= to)
            .OrderBy(i => i.MoscowDate)
            .ThenBy(i => i.Id)
            .Select(i => new
            {
                i.Id,
                i.ReservationId,
                i.User.VkId,
                i.ProductId,
                i.Product.Name,
                i.IssuedAt,
                i.MoscowDate,
                i.Status
            })
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Id,ReservationId,VkUserId,ProductId,ProductName,IssuedAt,MoscowDate,Status");
        foreach (var r in rows)
        {
            csv.AppendJoin(',',
                r.Id,
                r.ReservationId,
                r.VkId,
                r.ProductId,
                CsvEscape(r.Name),
                r.IssuedAt,
                r.MoscowDate,
                r.Status);
            csv.AppendLine();
        }

        return csv.ToString();
    }

    public async Task<string> ExportRegistrationsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var users = await context.Users
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var rows = users
            .Where(u =>
            {
                var day = clock.ToMoscowDate(u.RegisteredAt);
                return day >= from && day <= to;
            })
            .OrderBy(u => u.RegisteredAt)
            .Select(u => new
            {
                u.Id,
                u.VkId,
                u.RegisteredAt,
                MoscowDate = clock.ToMoscowDate(u.RegisteredAt),
                u.Balance,
                u.PrizeIssued
            })
            .ToList();

        var csv = new StringBuilder();
        csv.AppendLine("Id,VkUserId,RegisteredAt,MoscowDate,Balance,PrizeIssued");
        foreach (var r in rows)
        {
            csv.AppendJoin(',',
                r.Id,
                r.VkId,
                r.RegisteredAt,
                r.MoscowDate,
                r.Balance,
                r.PrizeIssued);
            csv.AppendLine();
        }

        return csv.ToString();
    }

    public async Task<string> ExportStocksCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var rows = await context.DailyStocks
            .AsNoTracking()
            .Include(d => d.Product)
            .Where(d => d.Date >= from && d.Date <= to)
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

        var csv = new StringBuilder();
        csv.AppendLine("ProductId,ProductName,Date,Quota,Reserved,Issued,Available");
        foreach (var r in rows)
        {
            csv.AppendJoin(',',
                r.ProductId,
                CsvEscape(r.ProductName),
                r.Date,
                r.Quota,
                r.Reserved,
                r.Issued,
                r.Quota - r.Reserved - r.Issued);
            csv.AppendLine();
        }

        return csv.ToString();
    }

    private static string CsvEscape(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuote = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        if (!needsQuote)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}