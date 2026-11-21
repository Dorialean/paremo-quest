using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public sealed class UserService : IUserService
{
    private readonly QuestContext _context;

    public UserService(QuestContext context)
    {
        _context = context;
    }

    public async Task<(UserDto User, bool IsNew)> GetOrCreateAsync(long vkUserId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, cancellationToken);

        if (user is not null)
        {
            return (ToDto(user), false);
        }

        var created = new User
        {
            VkId = vkUserId,
            RegisteredAt = DateTime.UtcNow,
            Balance = 0,
            PrizeIssued = false
        };

        _context.Users.Add(created);
        await _context.SaveChangesAsync(cancellationToken);

        return (ToDto(created), true);
    }

    public async Task<UserDto?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return user is null ? null : ToDto(user);
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.VkId, user.RegisteredAt, user.Balance, user.PrizeIssued);
}