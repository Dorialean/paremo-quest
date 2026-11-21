namespace Quest.Domain.Services;

public interface IReportService
{
    /// <summary>Начисления по дням.</summary>
    Task<IReadOnlyList<DailyAccrualRow>> GetDailyAccrualsAsync(CancellationToken cancellationToken = default);

    /// <summary>Сканирования по заданиям и зонам.</summary>
    Task<IReadOnlyList<ScanStatsRow>> GetScanStatsAsync(CancellationToken cancellationToken = default);

    /// <summary>Остатки призов по дням.</summary>
    Task<IReadOnlyList<StockRow>> GetStockReportAsync(CancellationToken cancellationToken = default);
}

public sealed record DailyAccrualRow(DateOnly Date, int Count, int TotalPoints);

public sealed record ScanStatsRow(int ActivityId, string ActivityName, int ZoneId, string ZoneName, int ScanCount);

public sealed record StockRow(int ProductId, string ProductName, DateOnly Date, int Quota, int Reserved, int Issued);