using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IProductService
{
    /// <summary>Каталог подарков с доступностью для конкретного пользователя (баллы + остаток на сегодня + не получал приз).</summary>
    Task<IReadOnlyList<ProductDto>> GetAvailableForUserAsync(int userId, CancellationToken cancellationToken = default);
}