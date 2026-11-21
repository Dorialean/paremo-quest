using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Администрирование дневных остатков призов со стороны админ-бота.</summary>
public interface IStockAdministrationService
{
    Task<IReadOnlyList<DailyStockViewDto>> GetStocksAsync(DateOnly date, CancellationToken ct);

    Task SetQuotaAsync(int administratorUserId, int productId, DateOnly date, int newQuota, string reason, CancellationToken ct);
}