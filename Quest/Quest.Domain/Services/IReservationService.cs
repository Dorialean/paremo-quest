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

    /// <summary>Отменяет просроченные брони и возвращает единицы в остаток дня.</summary>
    Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default);

    Task<ReservationDto?> GetActiveByBookingCodeAsync(string bookingCode, CancellationToken cancellationToken = default);
}