using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Администрирование персонала (роли, зоны, блокировка) со стороны админ-бота.</summary>
public interface IStaffAdministrationService
{
    Task<IReadOnlyList<StaffMemberDto>> GetStaffListAsync(CancellationToken ct);

    Task AssignRoleAsync(int administratorUserId, long staffVkUserId, int newRoleId, CancellationToken ct);

    Task AssignZoneAsync(int administratorUserId, long staffVkUserId, int? zoneId, CancellationToken ct);

    Task BlockStaffAsync(int administratorUserId, long staffVkUserId, CancellationToken ct);

    Task UnblockStaffAsync(int administratorUserId, long staffVkUserId, CancellationToken ct);
}