using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IUserService
{
    /// <summary>Получить-или-создать пользователя по проверенному VK ID (одна запись независимо от повторных входов).
    /// Гарантирует назначение роли «Пользователь». Работает безопасно при конкурентном первом входе.
    /// Returns: (пользователь, был ли создан впервые).</summary>
    Task<(User User, bool IsNew)> GetOrCreateAsync(long vkUserId, CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
}