using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IQrService
{
    /// <summary>Генерирует непрозрачный подписанный токен для задания и сохраняет QR-код в базе.</summary>
    Task<string> CreateActivityQrAsync(int activityId, CancellationToken cancellationToken = default);

    /// <summary>Расшифровывает токен → активность; проверяет включение и срок действия. Без медиа-генерации.</summary>
    Task<ActivityDto> ResolveActivityAsync(string token, CancellationToken cancellationToken = default);
}