using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IUserService
{
    /// <summary>Получить-или-создать карту по проверенному VK ID (одна карта независимо от повторных входов).
    /// Returns: (пользователь, был ли создан впервые).</summary>
    Task<(UserDto User, bool IsNew)> GetOrCreateAsync(long vkUserId, CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
}