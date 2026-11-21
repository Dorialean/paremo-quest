using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Запросы по броням и выдачам для админ-бота.</summary>
public interface IIssuanceAdministrationService
{
    Task<IReadOnlyList<ReservationViewDto>> GetActiveReservationsAsync(CancellationToken ct);

    Task<IReadOnlyList<IssuanceViewDto>> GetRecentIssuancesAsync(int take, CancellationToken ct);

    Task<IReadOnlyList<ReservationViewDto>> SearchReservationsAsync(string bookingCode, CancellationToken ct);
}