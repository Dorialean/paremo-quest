using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

public sealed class ReservationService(
    QuestContext context,
    IClock clock,
    IAuditService audit) : IReservationService
{
    private static readonly TimeSpan ReservationTtl = TimeSpan.FromHours(1);

    public async Task<ReservationDto?> CreateReservationAsync(int userId, int productId, CancellationToken cancellationToken = default)
    {
        var product = await context.Products
            .Include(p => p.ProductType)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), productId);

        var now = clock.UtcNow;
        var today = clock.MoscowToday;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Блокируем пользователя на время транзакции — сериализуем проверки приза и активной брони.
            var user = await context.Users
                .FromSqlInterpolated($"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR UPDATE""")
                .SingleAsync(cancellationToken);

            // На каждый тип товара — не более одного подарка. Проверяем именно этот тип,
            // а не глобальный флаг PrizeIssued (иначе значок блокировал бы браслет и т.д.).
            var alreadyIssuedThisType = await context.Issuances
                .AnyAsync(i => i.UserId == userId
                               && i.Status == IssuanceStatus.Issued
                               && i.Product.ProductTypeId == product.ProductTypeId,
                    cancellationToken);
            if (alreadyIssuedThisType)
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("Подарок этого типа уже получен.", "prize_already_issued");
            }

            // Ленивое истечение просроченных активных броней пользователя ДО проверки «уже активна».
            await ExpireUserReservationsAsync(userId, now, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (await context.Reservations.AnyAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("У вас уже есть активная бронь.", "active_reservation_exists");
            }

            if (product.ProductType.RequiredLevel > user.Balance)
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("Недостаточно баллов для этого подарка.", "insufficient_level");
            }

            // Атомарное бронирование последней единицы: условный UPDATE на DailyStocks.
            // ExecuteSqlInterpolatedAsync возвращает число затронутых строк и не требует
            // композиции над SQL (UPDATE ... RETURNING не композируется через FromSql).
            var affected = await context.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "DailyStocks" SET "Reserved" = "Reserved" + 1 WHERE "ProductId" = {productId} AND "Date" = {today} AND "Quota" - "Reserved" - "Issued" > 0""",
                cancellationToken);

            if (affected == 0)
            {
                // Остатка нет — бронь не создаём (без создания записи DailyStock с нулевой квотой).
                await transaction.CommitAsync(cancellationToken);
                return new ReservationDto(0, userId, 0, productId, product.Name, string.Empty, default, default, "OutOfStock");
            }

            // Строка остатка на сегодня гарантированно существует после успешного UPDATE.
            var dailyStockId = await context.DailyStocks
                .Where(d => d.ProductId == productId && d.Date == today)
                .Select(d => d.Id)
                .SingleAsync(cancellationToken);

            var reservation = new Reservation
            {
                UserId = userId,
                DailyStockId = dailyStockId,
                BookingCode = GenerateBookingCode(),
                CreatedAt = now,
                ExpiresAt = now.Add(ReservationTtl),
                MoscowDate = today,
                Status = ReservationStatus.Active
            };

            context.Reservations.Add(reservation);
            await context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new ReservationDto(
                reservation.Id,
                userId,
                reservation.DailyStockId,
                productId,
                product.Name,
                reservation.BookingCode,
                reservation.CreatedAt,
                reservation.ExpiresAt,
                reservation.Status.ToString());
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReservationDto?> GetCurrentForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var user = await context.Users
                .FromSqlInterpolated($"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR UPDATE""")
                .SingleAsync(cancellationToken);

            await ExpireUserReservationsAsync(userId, now, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            var current = await context.Reservations
                .AsNoTracking()
                .Include(r => r.DailyStock)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return current is null ? null : ToDto(current);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task CancelByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var reservation = await context.Reservations
                .Include(r => r.DailyStock)
                .FirstOrDefaultAsync(
                    r => r.UserId == userId && r.Status == ReservationStatus.Active && r.ExpiresAt >= now,
                    cancellationToken);

            if (reservation is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            reservation.Status = ReservationStatus.Cancelled;
            reservation.CancelledAt = now;
            reservation.CancelledByUserId = userId;
            if (reservation.DailyStock.Reserved > 0)
            {
                reservation.DailyStock.Reserved -= 1;
            }

            audit.Add(userId, "CancelReservation", nameof(Reservation), reservation.Id, "Active", "Cancelled", "Отмена пользователем");

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task ExpireIfNeededAsync(int reservationId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Блокируем строку брони и дневной остаток (через бронь) на время транзакции.
            var reservation = await context.Reservations
                .Include(r => r.DailyStock)
                .FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);

            if (reservation is null || reservation.Status != ReservationStatus.Active || reservation.ExpiresAt >= now)
            {
                // Идемпотентно для уже истёкших/завершённых/несуществующих.
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            if (reservation.DailyStock.Reserved > 0)
            {
                reservation.DailyStock.Reserved -= 1; // декремент ровно один раз (строка заблокирована)
            }

            reservation.Status = ReservationStatus.Expired;

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var staleIds = await context.Reservations
            .AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt < now)
            .OrderBy(r => r.Id)
            .Take(200)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        foreach (var id in staleIds)
        {
            await ExpireIfNeededAsync(id, cancellationToken);
        }

        return staleIds.Count;
    }

    public async Task<ReservationDto?> GetActiveByBookingCodeAsync(string bookingCode, CancellationToken cancellationToken = default)
    {
        var reservation = await context.Reservations
            .AsNoTracking()
            .Include(r => r.DailyStock)
            .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.BookingCode == bookingCode, cancellationToken);

        return reservation is null ? null : ToDto(reservation);
    }

    private async Task ExpireUserReservationsAsync(int userId, DateTime now, CancellationToken cancellationToken)
    {
        // «Ленивое» истечение: просроченные активные брони пользователя + возврат Reserved из дневного остатка.
        var stale = await context.Reservations
            .Where(r => r.UserId == userId && r.Status == ReservationStatus.Active && r.ExpiresAt < now)
            .Include(r => r.DailyStock)
            .ToListAsync(cancellationToken);

        foreach (var reservation in stale)
        {
            reservation.Status = ReservationStatus.Expired;
            if (reservation.DailyStock.Reserved > 0)
            {
                reservation.DailyStock.Reserved -= 1;
            }
        }
    }

    private static ReservationDto ToDto(Reservation r) =>
        new(
            r.Id,
            r.UserId,
            r.DailyStockId,
            r.DailyStock.ProductId,
            r.DailyStock.Product.Name,
            r.BookingCode,
            r.CreatedAt,
            r.ExpiresAt,
            r.Status.ToString());

    private static string GenerateBookingCode()
    {
        var bytes = new byte[24];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes);
    }
}