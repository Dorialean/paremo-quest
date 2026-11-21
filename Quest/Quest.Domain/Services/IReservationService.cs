using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public interface IReservationService
{
    /// <summary>Создаёт бронь на 15 минут атомарно (безопасно даже для последней единицы).
    /// Возвращает null, если бронь создать нельзя (уровень, приз уже получен, нет остатка).</summary>
    Task<ReservationDto?> CreateReservationAsync(
        int userId,
        int productId,
        CancellationToken cancellationToken = default);

    /// <summary>Возвращает текущую активную бронь пользователя, предварительно «лениво» истекая просроченные.</summary>
    Task<ReservationDto?> GetCurrentForUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Отмена активной брони пользователем (с записью в аудит).</summary>
    Task CancelByUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Истекает конкретную бронь, если она активна и прошла ExpiresAt (идемпотентно).</summary>
    Task ExpireIfNeededAsync(int reservationId, CancellationToken cancellationToken = default);

    /// <summary>Массовое истечение просроченных броней (для hosted-службы) в пакетном режиме.</summary>
    Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default);

    Task<ReservationDto?> GetActiveByBookingCodeAsync(string bookingCode, CancellationToken cancellationToken = default);
}