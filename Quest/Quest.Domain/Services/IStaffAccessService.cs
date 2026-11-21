using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public interface IStaffAccessService
{
    /// <summary>Загружает пользователя по VkId и проверяет, что он — активный сотрудник со штатной ролью.</summary>
    Task<User> RequireActiveStaffAsync(long vkUserId, CancellationToken ct);

    /// <summary>Дополнительно проверяет, что сотрудник принадлежит к одной из разрешённых ролей.</summary>
    Task<User> RequireRoleAsync(long vkUserId, IReadOnlyCollection<int> allowedRoleIds, CancellationToken ct);
}