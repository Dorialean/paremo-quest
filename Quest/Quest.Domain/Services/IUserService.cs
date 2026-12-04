using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IUserService
{
    /// <summary>Получить-или-создать пользователя по проверенному VK ID (одна запись независимо от повторных входов).
    /// Гарантирует назначение роли «Пользователь». Работает безопасно при конкурентном первом входе.
    /// Returns: (пользователь, был ли создан впервые).</summary>
    Task<(User User, bool IsNew)> GetOrCreateAsync(long vkUserId, CancellationToken cancellationToken = default);

    /// <summary>Получить-или-создать браузерного (гостевого) игрока по нормализованному
    /// идентификатору профиля ВК. VkId вычисляется детерминированно (см. VkAuthService),
    /// поэтому повторный вход возвращает ту же запись.</summary>
    Task<(User User, bool IsNew)> GetOrCreateGuestAsync(string profileSlug, CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
}