using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Администрирование игроков со стороны админ-бота.</summary>
public interface IPlayerAdministrationService
{
    Task<PlayerAdminDto?> FindByVkIdAsync(long vkUserId, CancellationToken ct);

    Task<IReadOnlyList<AccrualDto>> GetAccrualHistoryAsync(long vkUserId, CancellationToken ct);

    Task<IReadOnlyList<ReservationViewDto>> GetReservationHistoryAsync(long vkUserId, CancellationToken ct);

    Task<IReadOnlyList<IssuanceViewDto>> GetIssuanceHistoryAsync(long vkUserId, CancellationToken ct);

    Task<BalanceAdjustmentDto> AdjustBalanceAsync(int administratorUserId, long vkUserId, int delta, string reason, CancellationToken ct);
}