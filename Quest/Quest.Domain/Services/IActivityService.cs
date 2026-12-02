using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Чтение списка активных заданий для игрока (без админ-функций).</summary>
public interface IActivityService
{
    /// <summary>
    /// Активные задания, которые пользователь ещё не выполнил.
    /// Исключаются позиции с начислением, а также «сгоревшие» из-за
    /// взаимоисключающей группы (засчитана другая активность той же группы).
    /// </summary>
    Task<IReadOnlyList<AvailableActivityDto>> GetAvailableForUserAsync(int userId, CancellationToken cancellationToken = default);
}
