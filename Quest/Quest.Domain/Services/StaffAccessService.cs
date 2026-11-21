using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

public sealed class StaffAccessService(QuestContext context) : IStaffAccessService
{
    private static readonly int[] StaffRoleIds = [RoleIds.ZoneStaff, RoleIds.IssuanceStaff, RoleIds.Administrator];

    public async Task<User> RequireActiveStaffAsync(long vkUserId, CancellationToken ct)
    {
        var user = await context.Users
            .Include(u => u.UsersToRoles)
            .Include(u => u.StaffProfile)
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, ct)
            ?? throw new DomainException("Пользователь не найден.", "user_not_found");

        var staff = user.StaffProfile;
        if (staff is null || staff.Status != StaffStatus.Active)
        {
            throw new DomainException("Нет прав сотрудника.", "forbidden");
        }

        if (!user.UsersToRoles.Any(ur => StaffRoleIds.Contains(ur.RoleId)))
        {
            throw new DomainException("Нет прав сотрудника.", "forbidden");
        }

        return user;
    }

    public async Task<User> RequireRoleAsync(long vkUserId, IReadOnlyCollection<int> allowedRoleIds, CancellationToken ct)
    {
        var user = await RequireActiveStaffAsync(vkUserId, ct);

        if (!user.UsersToRoles.Any(ur => allowedRoleIds.Contains(ur.RoleId)))
        {
            throw new DomainException("Недостаточно прав для операции.", "forbidden");
        }

        return user;
    }
}