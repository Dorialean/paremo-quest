using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

/// <summary>Администрирование игроков. AdjustBalance выполняет атомарную транзакцию с блокировкой строки.</summary>
public sealed class PlayerAdministrationService(
    QuestContext context,
    IClock clock,
    IAuditService audit,
    IAccrualService accrualService,
    IStaffAccessService staffAccess) : IPlayerAdministrationService
{
    /// <summary>Максимально допустимое абсолютное изменение баланса за одну операцию (защита от ошибок ввода).</summary>
    private const int MaxDeltaAbs = 1_000_000;

    public async Task<PlayerAdminDto?> FindByVkIdAsync(long vkUserId, CancellationToken ct)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(u => u.UsersToRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.StaffProfile)
            .FirstOrDefaultAsync(u => u.VkId == vkUserId, ct);

        if (user is null)
        {
            return null;
        }

        return new PlayerAdminDto(
            user.Id,
            user.VkId,
            user.RegisteredAt,
            user.Balance,
            user.PrizeIssued,
            user.UsersToRoles.Select(ur => ur.Role.Name).ToList(),
            user.StaffProfile?.Status.ToString());
    }

    public async Task<IReadOnlyList<AccrualDto>> GetAccrualHistoryAsync(long vkUserId, CancellationToken ct)
    {
        var user = await FindUserAsync(vkUserId, ct);
        return await accrualService.GetForUserAsync(user.Id, ct);
    }

    public async Task<IReadOnlyList<ReservationViewDto>> GetReservationHistoryAsync(long vkUserId, CancellationToken ct)
    {
        var user = await FindUserAsync(vkUserId, ct);

        return await context.Reservations
            .AsNoTracking()
            .Include(r => r.DailyStock).ThenInclude(d => d.Product).ThenInclude(p => p.ProductType)
            .Where(r => r.UserId == user.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReservationViewDto(
                r.Id,
                r.BookingCode,
                r.User.VkId,
                r.DailyStock.ProductId,
                r.DailyStock.Product.Name,
                r.MoscowDate,
                r.CreatedAt,
                r.ExpiresAt,
                r.Status.ToString(),
                r.DailyStock.Product.ProductType.RequiredLevel))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<IssuanceViewDto>> GetIssuanceHistoryAsync(long vkUserId, CancellationToken ct)
    {
        var user = await FindUserAsync(vkUserId, ct);

        return await context.Issuances
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i => i.UserId == user.Id)
            .OrderByDescending(i => i.IssuedAt)
            .Select(i => new IssuanceViewDto(
                i.Id,
                i.ReservationId,
                i.User.VkId,
                i.ProductId,
                i.Product.Name,
                i.IssuedAt,
                i.Status.ToString(),
                i.ReversedAt))
            .ToListAsync(ct);
    }

    public async Task<BalanceAdjustmentDto> AdjustBalanceAsync(int administratorUserId, long vkUserId, int delta, string reason, CancellationToken ct)
    {
        await RequireAdministratorByUserIdAsync(administratorUserId, ct);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Не указана причина корректировки.", "forbidden");
        }

        if (delta == 0)
        {
            throw new DomainException("Изменение баланса не может быть нулевым.", "invalid_balance");
        }

        if (Math.Abs((long)delta) > MaxDeltaAbs)
        {
            throw new DomainException($"Изменение баланса слишком велико (|delta| > {MaxDeltaAbs}).", "invalid_balance");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            // Блокируем строку пользователя на время транзакции — сериализуем операции с балансом.
            var user = await context.Users
                .FromSqlInterpolated($"""SELECT * FROM "Users" WHERE "VkId" = {vkUserId} FOR UPDATE""")
                .SingleOrDefaultAsync(ct)
                ?? throw new NotFoundException("User", $"VkId={vkUserId}");

            var now = clock.UtcNow;
            var before = user.Balance;
            var after = before + delta;

            if (after < 0)
            {
                await transaction.RollbackAsync(ct);
                throw new DomainException("Баланс не может стать отрицательным.", "invalid_balance");
            }

            if (after > int.MaxValue)
            {
                await transaction.RollbackAsync(ct);
                throw new DomainException("Итоговый баланс превышает допустимый предел.", "invalid_balance");
            }

            user.Balance = after;

            var adjustment = new BalanceAdjustment
            {
                UserId = user.Id,
                Delta = delta,
                BalanceBefore = before,
                BalanceAfter = after,
                Reason = reason,
                AdjustedByUserId = administratorUserId,
                CreatedAt = now,
                MoscowDate = clock.MoscowToday
            };

            context.BalanceAdjustments.Add(adjustment);
            audit.Add(administratorUserId, "player.balance_adjust", nameof(BalanceAdjustment), adjustment.Id, before, after, reason);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new BalanceAdjustmentDto(
                adjustment.Id,
                user.Id,
                user.VkId,
                delta,
                before,
                after,
                reason,
                administratorUserId,
                now);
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

    private async Task<User> FindUserAsync(long vkUserId, CancellationToken ct) =>
        await context.Users.FirstOrDefaultAsync(u => u.VkId == vkUserId, ct)
        ?? throw new NotFoundException("User", $"VkId={vkUserId}");

    private async Task RequireAdministratorByUserIdAsync(int administratorUserId, CancellationToken ct)
    {
        var vkId = await context.Users
            .Where(u => u.Id == administratorUserId)
            .Select(u => (long?)u.VkId)
            .FirstOrDefaultAsync(ct);

        if (vkId is null)
        {
            throw new DomainException("Администратор не найден.", "forbidden");
        }

        await staffAccess.RequireRoleAsync(vkId.Value, [RoleIds.Administrator], ct);
    }
}