using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

public sealed class ReservationService : IReservationService
{
    private static readonly TimeSpan ReservationTtl = TimeSpan.FromMinutes(15);

    private readonly QuestContext _context;
    private readonly IClock _clock;

    public ReservationService(QuestContext context, IClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<ReservationDto?> CreateReservationAsync(int userId, int productId, CancellationToken cancellationToken = default)
    {
        // Один приз за всю выставку.
        if (await _context.Users.AnyAsync(u => u.Id == userId && u.PrizeIssued, cancellationToken))
        {
            throw new BusinessRuleException("Вы уже получили подарок.");
        }

        var user = await _context.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        var product = await _context.Products
            .Include(p => p.ProductType)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), productId);

        if (product.ProductType.RequiredLevel > user.Balance)
        {
            throw new BusinessRuleException("Недостаточно баллов для этого подарка.");
        }

        var today = _clock.MoscowToday;
        var now = _clock.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var stock = await _context.DailyStocks
                .FirstOrDefaultAsync(d => d.ProductId == productId && d.Date == today, cancellationToken)
                ?? new DailyStock
                {
                    ProductId = productId,
                    Date = today,
                    Quota = 0,
                    Reserved = 0,
                    Issued = 0
                };

            // Если квота ещё не задана, резервировать нечего.
            if (stock.Quota - stock.Reserved - stock.Issued <= 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new ReservationDto(0, userId, stock.Id, productId, product.Name, string.Empty, default, default, "OutOfStock");
            }

            // Атомарное бронирование: увеличиваем Reserved в той же транзакции с проверкой лимита.
            stock.Reserved += 1;
            if (stock.Quota - stock.Reserved - stock.Issued < 0)
            {
                stock.Reserved -= 1;
                await transaction.RollbackAsync(cancellationToken);
                return new ReservationDto(0, userId, stock.Id, productId, product.Name, string.Empty, default, default, "OutOfStock");
            }

            if (stock.Id == 0)
            {
                _context.DailyStocks.Add(stock);
            }

            var reservation = new Reservation
            {
                UserId = userId,
                DailyStock = stock,
                BookingCode = GenerateBookingCode(),
                CreatedAt = now,
                ExpiresAt = now.Add(ReservationTtl),
                Status = ReservationStatus.Active
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync(cancellationToken);

            // Чтобы перепривязать внешний ключ после SaveChanges.
            reservation.DailyStockId = stock.Id;
            await _context.SaveChangesAsync(cancellationToken);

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
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var stale = await _context.Reservations
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt < now)
            .ToListAsync(cancellationToken);

        var count = 0;
        foreach (var reservation in stale)
        {
            var stock = await _context.DailyStocks.FindAsync([reservation.DailyStockId], cancellationToken);
            if (stock is not null && stock.Reserved > 0)
            {
                stock.Reserved -= 1;
            }

            reservation.Status = ReservationStatus.Expired;
            count++;
        }

        if (count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return count;
    }

    public async Task<ReservationDto?> GetActiveByBookingCodeAsync(string bookingCode, CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .AsNoTracking()
            .Include(r => r.DailyStock)
            .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.BookingCode == bookingCode, cancellationToken);

        if (reservation is null)
        {
            return null;
        }

        return new ReservationDto(
            reservation.Id,
            reservation.UserId,
            reservation.DailyStockId,
            reservation.DailyStock.ProductId,
            reservation.DailyStock.Product.Name,
            reservation.BookingCode,
            reservation.CreatedAt,
            reservation.ExpiresAt,
            reservation.Status.ToString());
    }

    private static string GenerateBookingCode()
    {
        var bytes = new byte[12];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}