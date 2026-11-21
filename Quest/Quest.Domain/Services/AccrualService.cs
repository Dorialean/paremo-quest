using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

/// <summary>Ядро начисления баллов. Одна транзакция + уникальные ограничения БД защищают от дублей и параллелизма.</summary>
public sealed class AccrualService : IAccrualService
{
    private readonly QuestContext _context;

    public AccrualService(QuestContext context)
    {
        _context = context;
    }

    public async Task<AccrualResult> AccrueAsync(int userId, string qrToken, CancellationToken cancellationToken = default)
    {
        var qr = await _context.QrCodes
            .Include(q => q.Activity)
            .ThenInclude(a => a.ActivityType)
            .FirstOrDefaultAsync(q => q.Token == qrToken, cancellationToken);

        if (qr is null || !qr.Enabled)
        {
            return new AccrualResult(false, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, 0, null, null);
        }

        if (qr.ExpiresAt.HasValue && qr.ExpiresAt.Value < DateTime.UtcNow)
        {
            return new AccrualResult(false, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, 0, null, null);
        }

        var activity = qr.Activity;
        if (!activity.Enabled)
        {
            return new AccrualResult(false, "Задание недоступно.", 0, 0, activity.Id, activity.Name);
        }

        var user = await _context.Users.FirstAsync(u => u.Id == userId, cancellationToken);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1) Одно задание = один зачёт (уникальный индекс UserId+ActivityId ловит гонку).
            var existing = await _context.Accruals
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.ActivityId == activity.Id, cancellationToken);

            var totalForType = await _context.Accruals
                .Where(a => a.UserId == userId && a.Activity.ActivityTypeId == activity.ActivityTypeId)
                .SumAsync(a => (int?)a.Points, cancellationToken) ?? 0;

            if (existing is not null)
            {
                return new AccrualResult(false, "Баллы за эту активность уже начислены.", 0, user.Balance, activity.Id, activity.Name);
            }

            // 2) Покупки: совокупный предел по типу (MaxTotalPoints), доначисление только до предела.
            int pointsToAward;
            if (activity.ActivityType.MaxTotalPoints.HasValue)
            {
                var remaining = activity.ActivityType.MaxTotalPoints.Value - totalForType;
                if (remaining <= 0)
                {
                    return new AccrualResult(false, "Лимит баллов за покупки исчерпан.", 0, user.Balance, activity.Id, activity.Name);
                }

                pointsToAward = Math.Min(activity.Points, remaining);
            }
            else
            {
                pointsToAward = activity.Points;
            }

            var operationKey = $"acc:{userId}:{qrToken}";

            // 3) Хватайка: попытка учитывается один раз, исходы взаимоисключающие. Проверяем активность типа Hvatayka.
            if (Equals(activity.ActivityType.Name, "Hvatayka"))
            {
                var hvataykaTypes = await _context.ActivityTypes
                    .Where(t => t.Name == "Hvatayka")
                    .Select(t => t.Id)
                    .ToListAsync(cancellationToken);

                var attemptExists = await _context.Accruals
                    .AnyAsync(a => a.UserId == userId && hvataykaTypes.Contains(a.Activity.ActivityTypeId), cancellationToken);

                if (attemptExists)
                {
                    return new AccrualResult(false, "Попытка уже учтена.", 0, user.Balance, activity.Id, activity.Name);
                }
            }

            // Уникальный ключ операции страхует от повторной обработки того же QR.
            if (await _context.Accruals.AnyAsync(a => a.OperationKey == operationKey, cancellationToken))
            {
                return new AccrualResult(false, "Баллы за эту активность уже начислены.", 0, user.Balance, activity.Id, activity.Name);
            }

            var accrual = new Accrual
            {
                UserId = userId,
                ActivityId = activity.Id,
                QrCodeId = qr.Id,
                Points = pointsToAward,
                CreatedAt = DateTime.UtcNow,
                OperationKey = operationKey
            };

            _context.Accruals.Add(accrual);
            user.Balance += pointsToAward;
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new AccrualResult(true, $"Готово! +{pointsToAward} балла.", pointsToAward, user.Balance, activity.Id, activity.Name);
        }
        catch (DbUpdateException)
        {
            // Уникальное ограничение сработало — конкурентное начисление уже прошло.
            await transaction.RollbackAsync(cancellationToken);
            var currentBalance = (await _context.Users.AsNoTracking().FirstAsync(u => u.Id == userId, cancellationToken)).Balance;
            return new AccrualResult(false, "Баллы за эту активность уже начислены.", 0, currentBalance, activity.Id, activity.Name);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<AccrualDto>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var rows = await _context.Accruals
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AccrualDto(a.Id, a.UserId, a.ActivityId, a.QrCodeId, a.Points, a.CreatedAt, a.OperationKey))
            .ToListAsync(cancellationToken);

        return rows;
    }
}