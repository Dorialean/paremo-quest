using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;
using Quest.Domain.Services;

namespace Quest.VkBot.Services;

/// <summary>Регистрация сотрудника через бота: один-или-создать пользователя, заменить штатную роль,
/// реактивировать StaffProfile и записать аудит — всё в одной транзакции.</summary>
public sealed class StaffRegistrationService(
    QuestContext context,
    IUserService userService,
    IAuditService audit,
    IClock clock) : IStaffRegistrationService
{
    private static readonly int[] _staffRoleIds = [RoleIds.ZoneStaff, RoleIds.IssuanceStaff, RoleIds.Administrator];

    /// <summary>Регистрирует роль сотрудника для пользователя VK. Возвращает id пользователя.</summary>
    public async Task<int> RegisterAsync(long vkUserId, int roleId, CancellationToken ct)
    {
        if (roleId is not RoleIds.ZoneStaff and not RoleIds.IssuanceStaff and not RoleIds.Administrator)
        {
            throw new DomainException("Недопустимая роль сотрудника.", "forbidden");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var (user, _) = await userService.GetOrCreateAsync(vkUserId, ct);

            var staffRoles = await context.UsersToRoles
                .Where(ur => ur.UserId == user.Id && _staffRoleIds.Contains(ur.RoleId))
                .ToListAsync(ct);

            var oldRoleIds = staffRoles.Select(ur => ur.RoleId).ToArray();
            // Убираем только те роли, которые отличаются от новых (защита от избыточных удалений).
            foreach (var ur in staffRoles.Where(ur => ur.RoleId != roleId).ToList())
            {
                context.UsersToRoles.Remove(ur);
            }

            if (staffRoles.All(ur => ur.RoleId != roleId))
            {
                context.UsersToRoles.Add(new UserToRole { UserId = user.Id, RoleId = roleId });
            }

            var now = clock.UtcNow;
            var staff = await context.StaffProfiles.FirstOrDefaultAsync(s => s.UserId == user.Id, ct);
            if (staff is null)
            {
                staff = new StaffProfile
                {
                    UserId = user.Id,
                    // Для сотрудника зоны зона назначается позже администратором.
                    Status = StaffStatus.Active,
                    CreatedAt = now,
                    LastSeenAt = now
                };
                context.StaffProfiles.Add(staff);
            }
            else
            {
                staff.Status = StaffStatus.Active;
                staff.LastSeenAt = now;
            }

            audit.Add(user.Id, "staff.register", nameof(User), user.Id, oldRoleIds.Length == 0 ? null : string.Join(",", oldRoleIds), roleId.ToString(), null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return user.Id;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}

/// <summary>Контракт регистрации сотрудника через диалог бота.</summary>
public interface IStaffRegistrationService
{
    Task<int> RegisterAsync(long vkUserId, int roleId, CancellationToken ct);
}