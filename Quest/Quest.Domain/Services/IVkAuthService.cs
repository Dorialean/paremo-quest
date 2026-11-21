namespace Quest.Domain.Services;

public interface IVkAuthService
{
    /// <summary>Проверяет подписанные параметры запуска и возвращает проверенный VK ID.
    /// Никогда не доверяет сырому vk_user_id из произвольного поля.</summary>
    Task<long> VerifyAndGetVkUserIdAsync(
        int appId,
        long vkUserId,
        string? sign,
        string? queryString,
        CancellationToken cancellationToken = default);
}