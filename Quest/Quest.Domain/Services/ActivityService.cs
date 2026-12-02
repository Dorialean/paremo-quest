using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Активные задания, доступные конкретному игроку.</summary>
public sealed class ActivityService(QuestContext context) : IActivityService
{
    /// <summary>Ссылка для задания «Подписка в MAX».</summary>
    private const string MaxChannelUrl = "https://max.ru/channel_paremo";

    public async Task<IReadOnlyList<AvailableActivityDto>> GetAvailableForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        // Что пользователь уже получил: ID активностей и ключи групп.
        var doneActivityIds = await context.Accruals
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => a.ActivityId)
            .ToListAsync(cancellationToken);

        var doneGroupKeys = await context.Accruals
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.ExclusiveGroupKey != null)
            .Select(a => a.ExclusiveGroupKey!)
            .Distinct()
            .ToListAsync(cancellationToken);

        var doneIds = doneActivityIds.ToHashSet();
        var doneGroups = doneGroupKeys.ToHashSet(StringComparer.Ordinal);

        var activities = await context.Activities
            .AsNoTracking()
            .Include(a => a.Zone)
            .Include(a => a.ActivityType)
            .Where(a => a.Enabled)
            .OrderBy(a => a.Zone.Order)
            .ThenBy(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.Name,
                a.Description,
                ZoneName = a.Zone.Name,
                a.Points,
                TypeCode = a.ActivityType.Code,
                a.ExclusiveGroupKey,
            })
            .ToListAsync(cancellationToken);

        var result = new List<AvailableActivityDto>(activities.Count);
        foreach (var a in activities)
        {
            if (doneIds.Contains(a.Id))
            {
                continue;
            }

            // Взаимоисключающая группа: если из неё уже что-то засчитано — позиция недоступна.
            if (!string.IsNullOrEmpty(a.ExclusiveGroupKey) && doneGroups.Contains(a.ExclusiveGroupKey))
            {
                continue;
            }

            result.Add(new AvailableActivityDto(
                a.Id,
                a.Name,
                string.IsNullOrWhiteSpace(a.Description) ? null : a.Description,
                string.IsNullOrWhiteSpace(a.ZoneName) ? null : a.ZoneName,
                a.Points,
                a.TypeCode,
                ResolveLink(a.Name, a.TypeCode)));
        }

        return result;
    }

    /// <summary>
    /// Внешняя ссылка для задания. Сейчас — только «Подписка в MAX»;
    /// определение по названию, т.к. в БД нет поля со ссылкой.
    /// </summary>
    private static string? ResolveLink(string name, string typeCode)
    {
        if (name.Contains("MAX", StringComparison.OrdinalIgnoreCase))
        {
            return MaxChannelUrl;
        }

        // Заглушка на будущее: если появятся типы с обязательным переходом.
        _ = typeCode;
        return null;
    }
}
