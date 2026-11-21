using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Contracts.Responses;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Ядро начисления баллов. Конкурентно-безопасно: блокировка строки пользователя (FOR UPDATE),
/// транзакция и уникальные ограничения БД защищают от дублей и гонок.</summary>
public sealed class AccrualService(QuestContext context, IClock clock) : IAccrualService
{
    public async Task<AccrualResult> AccrueAsync(int userId, string qrToken, CancellationToken cancellationToken = default)
    {
        var qr = await context.QrCodes
            .Include(q => q.Activity)
            .ThenInclude(a => a.ActivityType)
            .FirstOrDefaultAsync(q => q.Token == qrToken, cancellationToken);

        if (qr is null || !qr.Enabled)
        {
            return new AccrualResult(false, ScanQrStatus.QrUnavailable, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, 0, null, null);
        }

        if (qr.ExpiresAt.HasValue && qr.ExpiresAt.Value < clock.UtcNow)
        {
            return new AccrualResult(false, ScanQrStatus.QrUnavailable, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, 0, null, null);
        }

        var activity = qr.Activity;
        if (!activity.Enabled)
        {
            return new AccrualResult(false, ScanQrStatus.ActivityUnavailable, "Задание недоступно.", 0, 0, activity.Id, activity.Name);
        }

        var today = clock.MoscowToday;
        var now = clock.UtcNow;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Блокируем строку пользователя на время транзакции — сериализуем начисления/баланс.
            var user = await context.Users
                .FromSqlInterpolated($"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR UPDATE""")
                .SingleAsync(cancellationToken);

            // Повторная проверка QR внутри транзакции (после захвата блокировки).
            var lockedQr = await context.QrCodes
                .Include(q => q.Activity)
                .ThenInclude(a => a.ActivityType)
                .FirstOrDefaultAsync(q => q.Token == qrToken, cancellationToken);

            if (lockedQr is null || !lockedQr.Enabled)
            {
                await transaction.CommitAsync(cancellationToken);
                return new AccrualResult(false, ScanQrStatus.QrUnavailable, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, user.Balance, null, null);
            }

            if (lockedQr.ExpiresAt.HasValue && lockedQr.ExpiresAt.Value < now)
            {
                await transaction.CommitAsync(cancellationToken);
                return new AccrualResult(false, ScanQrStatus.QrUnavailable, "QR-код недоступен. Обратитесь к сотруднику зоны.", 0, user.Balance, null, null);
            }

            var lockedActivity = lockedQr.Activity;
            if (!lockedActivity.Enabled)
            {
                await transaction.CommitAsync(cancellationToken);
                return new AccrualResult(false, ScanQrStatus.ActivityUnavailable, "Задание недоступно.", 0, user.Balance, lockedActivity.Id, lockedActivity.Name);
            }

            // 1) Одно задание = один зачёт (уникальный индекс UserId+ActivityId ловит гонку).
            var existing = await context.Accruals
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.ActivityId == lockedActivity.Id, cancellationToken);

            if (existing is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                return new AccrualResult(false, ScanQrStatus.AlreadyCompleted, "Баллы за эту активность уже начислены.", 0, user.Balance, lockedActivity.Id, lockedActivity.Name);
            }

            // 2) Хватайка: попытка учитывается один раз, исходы взаимоисключающие.
            if (IsClawType(lockedActivity.ActivityType))
            {
                var attemptExists = await HasClawAttemptAsync(userId, cancellationToken);
                if (attemptExists)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return new AccrualResult(false, ScanQrStatus.AttemptAlreadyRecorded, "Попытка уже учтена.", 0, user.Balance, lockedActivity.Id, lockedActivity.Name);
                }
            }

            // 3) Взаимоисключающая группа: если задание в группе, засчитывается только одно из группы.
            if (!string.IsNullOrEmpty(lockedActivity.ExclusiveGroupKey))
            {
                var groupExists = await context.Accruals
                    .AsNoTracking()
                    .AnyAsync(a => a.UserId == userId && a.ExclusiveGroupKey == lockedActivity.ExclusiveGroupKey, cancellationToken);

                if (groupExists)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return new AccrualResult(false, ScanQrStatus.AlreadyCompleted, "Баллы за эту активность уже начислены.", 0, user.Balance, lockedActivity.Id, lockedActivity.Name);
                }
            }

            // 4) Лимит баллов за покупки: не более MaxTotalPoints (покупки = 8) за текущий день по Москве.
            int pointsToAward;
            if (lockedActivity.ActivityType.MaxTotalPoints.HasValue)
            {
                var totalForType = await context.Accruals
                    .Where(a => a.UserId == userId
                                && a.Activity.ActivityTypeId == lockedActivity.ActivityTypeId
                                && a.MoscowDate == today)
                    .SumAsync(a => (int?)a.Points, cancellationToken) ?? 0;

                var remaining = lockedActivity.ActivityType.MaxTotalPoints.Value - totalForType;
                if (remaining <= 0)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return new AccrualResult(false, ScanQrStatus.PurchaseLimitReached, "Лимит баллов за покупки исчерпан.", 0, user.Balance, lockedActivity.Id, lockedActivity.Name);
                }

                pointsToAward = Math.Min(lockedActivity.Points, remaining);
            }
            else
            {
                pointsToAward = lockedActivity.Points;
            }

            var operationKey = $"accrual:{userId}:{lockedActivity.Id}";

            var accrual = new Accrual
            {
                UserId = userId,
                ActivityId = lockedActivity.Id,
                QrCodeId = lockedQr.Id,
                Points = pointsToAward,
                CreatedAt = now,
                MoscowDate = today,
                ExclusiveGroupKey = lockedActivity.ExclusiveGroupKey,
                OperationKey = operationKey
            };

            context.Accruals.Add(accrual);
            user.Balance += pointsToAward;
            await context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new AccrualResult(true, ScanQrStatus.Awarded, $"Готово! +{pointsToAward} балла.", pointsToAward, user.Balance, lockedActivity.Id, lockedActivity.Name);
        }
        catch (DbUpdateException)
        {
            // Уникальное ограничение сработало — конкурентное начисление уже прошло.
            await transaction.RollbackAsync(cancellationToken);
            var balance = await context.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Balance).FirstOrDefaultAsync(cancellationToken);
            return new AccrualResult(false, ScanQrStatus.AlreadyCompleted, "Баллы за эту активность уже начислены.", 0, balance, activity.Id, activity.Name);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<AccrualDto>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var rows = await context.Accruals
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AccrualDto(a.Id, a.UserId, a.ActivityId, a.Activity.Name, a.QrCodeId, a.Points, a.CreatedAt, a.OperationKey))
            .ToListAsync(cancellationToken);

        return rows;
    }

    private Task<bool> HasClawAttemptAsync(int userId, CancellationToken cancellationToken)
    {
        var typeIds = context.ActivityTypes
            .Where(t => t.Code == "claw")
            .Select(t => t.Id);

        return context.Accruals
            .AnyAsync(a => a.UserId == userId && typeIds.Contains(a.Activity.ActivityTypeId), cancellationToken);
    }

    private static bool IsClawType(ActivityType type) =>
        type.Code == "claw";
}