using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

public sealed class IssuanceService : IIssuanceService
{
    private readonly QuestContext _context;
    private readonly IClock _clock;

    public IssuanceService(QuestContext context, IClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<IssueScanOutcome> ScanAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .Include(r => r.DailyStock)
            .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.BookingCode == bookingCode, cancellationToken);

        if (reservation is null)
        {
            return new IssueScanOutcome(false, "Бронь не найдена.", null, null, null, null);
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            var msg = reservation.Status switch
            {
                ReservationStatus.Completed => "Подарок уже выдан.",
                ReservationStatus.Expired => "Бронь истекла.",
                ReservationStatus.Cancelled => "Бронь отменена.",
                _ => "Бронь недоступна."
            };

            return new IssueScanOutcome(false, msg, null, null, null, null);
        }

        if (reservation.ExpiresAt < _clock.UtcNow)
        {
            return new IssueScanOutcome(false, "Бронь истекла. Оформ «выдано» невозможно.", null, null, null, null);
        }

        var product = reservation.DailyStock.Product;
        return new IssueScanOutcome(true, "Готов к выдаче", product.Id, product.Name, product.PhotoUrl, reservation.ExpiresAt);
    }

    public async Task<IssueConfirmOutcome> ConfirmAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .Include(r => r.DailyStock)
            .ThenInclude(d => d.Product)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.BookingCode == bookingCode, cancellationToken);

        if (reservation is null)
        {
            return new IssueConfirmOutcome(false, "Бронь не найдена.", null, null);
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            return new IssueConfirmOutcome(false, "Бронь уже обработана.", null, null);
        }

        if (reservation.ExpiresAt < _clock.UtcNow)
        {
            return new IssueConfirmOutcome(false, "Бронь истекла.", null, null);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            reservation.Status = ReservationStatus.Completed;

            var issuance = new Issuance
            {
                ReservationId = reservation.Id,
                UserId = reservation.UserId,
                ProductId = reservation.DailyStock.ProductId,
                ConfirmedBy = staffUserId,
                IssuedAt = _clock.UtcNow
            };

            _context.Issuances.Add(issuance);

            var stock = reservation.DailyStock;
            // Зарезервированный экземпляр переходит в «выдано».
            stock.Reserved -= 1;
            stock.Issued += 1;

            // Помечаем пользователя как получившего приз — повторный обмен блокируется.
            reservation.User.PrizeIssued = true;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new IssueConfirmOutcome(true, "Выдано.", reservation.DailyStock.ProductId, reservation.DailyStock.Product.Name);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task ConfirmCancelAsync(int staffUserId, string bookingCode, string reason, CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .Include(r => r.DailyStock)
            .FirstOrDefaultAsync(r => r.BookingCode == bookingCode, cancellationToken)
            ?? throw new NotFoundException(nameof(Reservation), bookingCode);

        if (reservation.Status != ReservationStatus.Active)
        {
            throw new BusinessRuleException("Бронь уже обработана.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            reservation.Status = ReservationStatus.Cancelled;
            if (reservation.DailyStock.Reserved > 0)
            {
                reservation.DailyStock.Reserved -= 1;
            }

            var log = new AuditLog
            {
                ActorUserId = staffUserId,
                Action = "CancelIssuance",
                EntityType = nameof(Reservation),
                EntityId = reservation.Id,
                Reason = reason
            };

            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}