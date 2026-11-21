using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public interface IStockService
{
    /// <summary>Возвращает или создаёт дневной остаток для товара на указанную дату (день по Москве).</summary>
    Task<DailyStock> GetOrCreateDailyStockAsync(int productId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>Проверяет наличие свободных единиц на дату.</summary>
    Task<bool> HasAvailabilityAsync(int productId, DateOnly date, CancellationToken cancellationToken = default);
}