using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Администрирование активностей и QR-кодов со стороны админ-бота.</summary>
public interface IActivityAdministrationService
{
    Task<IReadOnlyList<ActivityAdminDto>> GetActivitiesAsync(CancellationToken ct);

    Task SetActivityPointsAsync(int administratorUserId, int activityId, int points, CancellationToken ct);

    Task SetActivityEnabledAsync(int administratorUserId, int activityId, bool enabled, CancellationToken ct);

    Task<QrCodeViewDto> CreateQrAsync(int administratorUserId, int activityId, CancellationToken ct);

    Task DisableQrAsync(int administratorUserId, int qrCodeId, CancellationToken ct);

    Task<QrCodeViewDto> ReissueQrAsync(int administratorUserId, int activityId, CancellationToken ct);
}