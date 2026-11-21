using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IProductService
{
    /// <summary>Каталог ВСЕХ включённых подарков с вычисленной доступностью для конкретного пользователя.
    /// Доступность считается в одном запросе (баллы + остаток на сегодня + уже получил приз).</summary>
    Task<IReadOnlyList<ProductDto>> GetCatalogAsync(int userId, CancellationToken cancellationToken = default);
}