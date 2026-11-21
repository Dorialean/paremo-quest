using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IReportService
{
    /// <summary>Начисления по дням.</summary>
    Task<IReadOnlyList<DailyAccrualRow>> GetDailyAccrualsAsync(CancellationToken cancellationToken = default);

    /// <summary>Сканирования по заданиям и зонам.</summary>
    Task<IReadOnlyList<ScanStatsRow>> GetScanStatsAsync(CancellationToken cancellationToken = default);

    /// <summary>Остатки призов по дням.</summary>
    Task<IReadOnlyList<StockRow>> GetStockReportAsync(CancellationToken cancellationToken = default);

    /// <summary>Суточная сводка по дате (регистрации, начисления, выдачи, брони) для админ-меню.</summary>
    Task<IReadOnlyList<ReportSummaryRow>> GetDailySummaryAsync(DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>CSV-экспорт начислений за период.</summary>
    Task<string> ExportAccrualsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>CSV-экспорт броней за период.</summary>
    Task<string> ExportReservationsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>CSV-экспорт выдач за период.</summary>
    Task<string> ExportIssuancesCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>CSV-экспорт регистраций/пользователей за период.</summary>
    Task<string> ExportRegistrationsCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>CSV-экспорт остатков призов за период.</summary>
    Task<string> ExportStocksCsvAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

public sealed record DailyAccrualRow(DateOnly Date, int Count, int TotalPoints);

public sealed record ScanStatsRow(int ActivityId, string ActivityName, int ZoneId, string ZoneName, int ScanCount);

public sealed record StockRow(int ProductId, string ProductName, DateOnly Date, int Quota, int Reserved, int Issued);