using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

public sealed class UserService(QuestContext context) : IUserService
{
    public Task<(User User, bool IsNew)> GetOrCreateGuestAsync(string profileSlug, CancellationToken cancellationToken = default)
    {
        var guestVkId = VkProfileNormalizer.ResolveGuestVkId(profileSlug);
        return GetOrCreateAsync(guestVkId, cancellationToken);
    }

    public async Task<(User User, bool IsNew)> GetOrCreateAsync(long vkUserId, CancellationToken cancellationToken = default)
    {
        var user = await LoadAsync(vkUserId, cancellationToken);

        if (user is not null)
        {
            await EnsurePlayerRoleAsync(user, cancellationToken);
            return (user, false);
        }

        user = new User
        {
            VkId = vkUserId,
            RegisteredAt = DateTime.UtcNow,
            Balance = 0,
            PrizeIssued = false,
            UsersToRoles = [new UserToRole { RoleId = RoleIds.Player }]
        };

        context.Users.Add(user);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return (user, true);
        }
        catch (DbUpdateException)
        {
            // Конкурентный первый вход: другой запрос успел создать пользователя с тем же VkId.
            // Уникальный индекс по VkId сработал как блокировка — перечитываем созданную запись.
            context.ChangeTracker.Clear();
            var existing = await LoadAsync(vkUserId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return (existing, false);
        }
    }

    public async Task<UserDto?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return user is null ? null : ToDto(user);
    }

    private Task<User?> LoadAsync(long vkUserId, CancellationToken cancellationToken) =>
        context.Users
            .Include(u => u.UsersToRoles)
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, cancellationToken);

    private async Task EnsurePlayerRoleAsync(User user, CancellationToken cancellationToken)
    {
        if (user.UsersToRoles.Any(ur => ur.RoleId == RoleIds.Player))
        {
            return;
        }

        user.UsersToRoles.Add(new UserToRole { RoleId = RoleIds.Player });
        await context.SaveChangesAsync(cancellationToken);
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.VkId, user.RegisteredAt, user.Balance, user.PrizeIssued);
}