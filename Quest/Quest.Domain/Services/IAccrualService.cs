using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IAccrualService
{
    /// <summary>Начисляет баллы по результату сканирования QR. Возвращает результат операции
    /// (успех, статус, количество баллов, новый баланс, сообщение). Атомарно и защищено от параллелизма.</summary>
    Task<AccrualResult> AccrueAsync(int userId, string qrToken, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AccrualDto>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
}

public sealed record AccrualResult(
    bool Success,
    ScanQrStatus Status,
    string Message,
    int PointsAwarded,
    int NewBalance,
    int? ActivityId,
    string? ActivityName);