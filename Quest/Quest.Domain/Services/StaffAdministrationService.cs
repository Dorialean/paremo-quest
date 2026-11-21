using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

/// <summary>
/// Администрирование персонала. Каждая изменяющая операция вызывается только после проверки
/// роли «Администратор» на уровне сервиса (см. RequireRoleAsync) и выполняется в собственной транзакции.
/// </summary>
public sealed class StaffAdministrationService(
    QuestContext context,
    IAuditService audit,
    IStaffAccessService staffAccess) : IStaffAdministrationService
{
    private static readonly int[] StaffRoleIds = [RoleIds.ZoneStaff, RoleIds.IssuanceStaff, RoleIds.Administrator];

    public async Task<IReadOnlyList<StaffMemberDto>> GetStaffListAsync(CancellationToken ct)
    {
        var users = await context.Users
            .AsNoTracking()
            .Include(u => u.UsersToRoles)
            .ThenInclude(ur => ur.Role)
            .Include(u => u.StaffProfile)
            .Where(u => u.UsersToRoles.Any(ur => StaffRoleIds.Contains(ur.RoleId)) || u.StaffProfile != null)
            .OrderBy(u => u.Id)
            .ToListAsync(ct);

        return users
            .Select(u => new StaffMemberDto(
                u.Id,
                u.VkId,
                u.UsersToRoles.Where(ur => StaffRoleIds.Contains(ur.RoleId)).Select(ur => ur.Role.Name).ToList(),
                u.StaffProfile is null ? "None" : u.StaffProfile.Status.ToString(),
                u.StaffProfile?.ZoneId,
                u.StaffProfile?.LastSeenAt))
            .OrderBy(m => m.UserId)
            .ToList();
    }

    public async Task AssignRoleAsync(int administratorUserId, long staffVkUserId, int newRoleId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        if (newRoleId is not RoleIds.ZoneStaff and not RoleIds.IssuanceStaff and not RoleIds.Administrator)
        {
            throw new DomainException("Недопустимая роль сотрудника.", "forbidden");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var user = await LoadStaffUserAsync(staffVkUserId, ct)
                ?? throw new NotFoundException("User", $"VkId={staffVkUserId}");

            var currentStaffRoles = user.UsersToRoles.Where(ur => StaffRoleIds.Contains(ur.RoleId)).ToList();
            var currentRoleIds = currentStaffRoles.Select(ur => ur.RoleId).ToArray();

            if (currentRoleIds.Contains(newRoleId))
            {
                await transaction.CommitAsync(ct);
                return; // роль уже установлена — ничего не делаем.
            }

            if (newRoleId != RoleIds.Administrator)
            {
                // Текущая роль admin уходит (заменяется) — проверяем, что админов останется >= 1.
                var isRemovingAdmin = currentRoleIds.Contains(RoleIds.Administrator);
                await EnsureNotLastAdminAsync(currentRoleIds, [RoleIds.Administrator], isRemovingAdmin, ct);
            }

            var oldRoleIds = string.Join(",", currentRoleIds);
            foreach (var ur in currentStaffRoles)
            {
                context.UsersToRoles.Remove(ur);
            }

            user.UsersToRoles.Add(new UserToRole { UserId = user.Id, RoleId = newRoleId });
            await EnsureStaffProfileAsync(user, ct);

            audit.Add(administratorUserId, "staff.role_change", nameof(User), user.Id, oldRoleIds, newRoleId.ToString(), null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task AssignZoneAsync(int administratorUserId, long staffVkUserId, int? zoneId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var user = await LoadStaffUserAsync(staffVkUserId, ct)
                ?? throw new NotFoundException("User", $"VkId={staffVkUserId}");

            var staff = await EnsureStaffProfileAsync(user, ct);

            var isZoneStaff = user.UsersToRoles.Any(ur => ur.RoleId == RoleIds.ZoneStaff);
            if (!isZoneStaff && zoneId.HasValue)
            {
                throw new DomainException("Зону можно назначить только сотруднику зоны.", "forbidden");
            }

            if (!isZoneStaff)
            {
                zoneId = null;
            }
            else if (zoneId.HasValue)
            {
                var zoneExists = await context.Zones.AnyAsync(z => z.Id == zoneId.Value, ct);
                if (!zoneExists)
                {
                    throw new DomainException("Зона не найдена.", "not_found");
                }
            }

            var oldZone = staff.ZoneId;
            staff.ZoneId = zoneId;

            audit.Add(administratorUserId, "staff.zone_assign", nameof(StaffProfile), user.Id, oldZone?.ToString(), zoneId?.ToString(), null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task BlockStaffAsync(int administratorUserId, long staffVkUserId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var user = await LoadStaffUserAsync(staffVkUserId, ct)
                ?? throw new NotFoundException("User", $"VkId={staffVkUserId}");

            var staff = await EnsureStaffProfileAsync(user, ct);

            var roleIds = user.UsersToRoles.Where(ur => StaffRoleIds.Contains(ur.RoleId)).Select(ur => ur.RoleId).ToArray();
            if (roleIds.Contains(RoleIds.Administrator) && staff.Status == StaffStatus.Active)
            {
                await EnsureNotLastAdminAsync(roleIds, [RoleIds.Administrator], true, ct);
            }

            staff.Status = StaffStatus.Blocked;
            audit.Add(administratorUserId, "staff.block", nameof(StaffProfile), user.Id, StaffStatus.Active.ToString(), StaffStatus.Blocked.ToString(), null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UnblockStaffAsync(int administratorUserId, long staffVkUserId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        var user = await LoadStaffUserAsync(staffVkUserId, ct)
            ?? throw new NotFoundException("User", $"VkId={staffVkUserId}");

        var staff = await EnsureStaffProfileAsync(user, ct);
        staff.Status = StaffStatus.Active;

        audit.Add(administratorUserId, "staff.unblock", nameof(StaffProfile), user.Id, StaffStatus.Blocked.ToString(), StaffStatus.Active.ToString(), null);

        await context.SaveChangesAsync(ct);
    }

    private async Task<User> RequireAdministratorAsync(int administratorUserId, CancellationToken ct)
    {
        var vkId = await context.Users
            .Where(u => u.Id == administratorUserId)
            .Select(u => (long?)u.VkId)
            .FirstOrDefaultAsync(ct);

        if (vkId is null)
        {
            throw new DomainException("Администратор не найден.", "forbidden");
        }

        // Проверяем, что действующее лицо — активный сотрудник с ролью «Администратор».
        return await staffAccess.RequireRoleAsync(vkId.Value, [RoleIds.Administrator], ct);
    }

    private async Task EnsureNotLastAdminAsync(
        int[] currentRoleIds,
        IReadOnlyCollection<int> targetRoleIds,
        bool isRemovingAdmin,
        CancellationToken ct)
    {
        if (!isRemovingAdmin)
        {
            return;
        }

        var activeAdmins = await context.Users
            .AsNoTracking()
            .Include(u => u.UsersToRoles)
            .Where(u => u.StaffProfile != null && u.StaffProfile.Status == StaffStatus.Active)
            .SelectMany(u => u.UsersToRoles)
            .CountAsync(ur => ur.RoleId == RoleIds.Administrator, ct);

        if (activeAdmins <= 1)
        {
            throw new DomainException("Нельзя удалить последнего активного администратора.", "forbidden");
        }
    }

    private async Task<StaffProfile> EnsureStaffProfileAsync(User user, CancellationToken ct)
    {
        if (user.StaffProfile is not null)
        {
            return user.StaffProfile;
        }

        var staff = new StaffProfile
        {
            UserId = user.Id,
            Status = StaffStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        context.StaffProfiles.Add(staff);
        user.StaffProfile = staff;
        await context.SaveChangesAsync(ct);

        return staff;
    }

    private Task<User?> LoadStaffUserAsync(long vkUserId, CancellationToken ct) =>
        context.Users
            .Include(u => u.UsersToRoles)
            .Include(u => u.StaffProfile)
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, ct);
}