using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

public sealed class IssuanceService(
    QuestContext context,
    IClock clock,
    IAuditService audit,
    IBookingQrPayloadBuilder bookingPayload) : IIssuanceService
{
    private static readonly int[] CancelAllowedRoles = [RoleIds.IssuanceStaff, RoleIds.Administrator];
    private static readonly int[] ReverseAllowedRoles = [RoleIds.Administrator];

    public async Task<IssueScanOutcome> ScanAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default)
    {
        var code = bookingPayload.Parse(bookingCode) ?? string.Empty;
        var reservation = await context.Reservations
            .Include(r => r.DailyStock)
            .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.BookingCode == code, cancellationToken);

        if (reservation is null)
        {
            return new IssueScanOutcome(false, "Бронь не найдена.", null, null, null, null);
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            return new IssueScanOutcome(false, StatusMessage(reservation.Status), null, null, null, null);
        }

        if (reservation.ExpiresAt < clock.UtcNow)
        {
            return new IssueScanOutcome(false, "Бронь истекла. Оформ «выдано» невозможно.", null, null, null, null);
        }

        var product = reservation.DailyStock.Product;
        return new IssueScanOutcome(true, "Готов к выдаче", product.Id, product.Name, product.PhotoUrl, reservation.ExpiresAt, reservation.BookingCode);
    }

    public async Task<IssueConfirmOutcome> ConfirmAsync(int staffUserId, string bookingCode, CancellationToken cancellationToken = default)
    {
        var code = bookingPayload.Parse(bookingCode) ?? string.Empty;
        var reservation = await context.Reservations
            .Include(r => r.DailyStock)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.BookingCode == code, cancellationToken);

        if (reservation is null)
        {
            return new IssueConfirmOutcome(false, "Бронь не найдена.", null, null);
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            return new IssueConfirmOutcome(false, StatusMessage(reservation.Status), reservation.DailyStock.ProductId, reservation.DailyStock.Product.Name);
        }

        var now = clock.UtcNow;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Захватываем строковую блокировку резервации, чтобы два параллельных ConfirmAsync
            // сериализовались на одной строке: второй дождётся коммита первого и увидит Completed,
            // вернув определённый бизнес-результат вместо нарушения уникальности (дубля выдачи).
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"Reservations\" WHERE \"Id\" = {reservation.Id} FOR UPDATE",
                cancellationToken);

            // Сбрасываем change-tracker, чтобы перечитать свежее состояние строки после захвата
            // блокировки (иначе вернулись бы устаревшие tracked-данные `Active` из первого запроса).
            context.ChangeTracker.Clear();

            // Повторно блокируем резервацию и проверяем внутри транзакции.
            var locked = await context.Reservations
                .Include(r => r.DailyStock)
                .ThenInclude(d => d.Product)
                .ThenInclude(p => p.ProductType)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == reservation.Id, cancellationToken);

            if (locked is null || locked.Status != ReservationStatus.Active)
            {
                await transaction.CommitAsync(cancellationToken);
                return new IssueConfirmOutcome(false, "Бронь уже обработана.", reservation?.DailyStock?.ProductId, reservation?.DailyStock?.Product?.Name);
            }

            if (locked.ExpiresAt < now)
            {
                // Истекла — ставим Expired и возвращаем единицу, без выдачи.
                locked.Status = ReservationStatus.Expired;
                if (locked.DailyStock.Reserved > 0)
                {
                    locked.DailyStock.Reserved -= 1;
                }

                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new IssueConfirmOutcome(false, "Бронь истекла.", locked.DailyStock.ProductId, locked.DailyStock.Product.Name);
            }

            var productTypeId = locked.DailyStock.Product.ProductTypeId;

            // На каждый тип товара — не более одного подарка.
            var alreadyIssuedThisType = await context.Issuances
                .AnyAsync(i => i.UserId == locked.UserId
                               && i.Status == IssuanceStatus.Issued
                               && i.Product.ProductTypeId == productTypeId,
                    cancellationToken);
            if (alreadyIssuedThisType)
            {
                // Штатный бизнес-результат, а не ошибка. Транзакцию завершаем коммитом
                // (изменений нет) и возвращаем понятный ответ вместо исключения —
                // иначе бот показывал бы «Произошла ошибка» и затем падал на Rollback
                // уже завершённой транзакции.
                await transaction.CommitAsync(cancellationToken);
                return new IssueConfirmOutcome(false, "Подарок этого типа уже получен.",
                    locked.DailyStock.ProductId, locked.DailyStock.Product.Name);
            }

            // Списываем баллы за подарок (цена = RequiredLevel типа товара).
            var price = locked.DailyStock.Product.ProductType.RequiredLevel;
            if (locked.User.Balance < price)
            {
                await transaction.CommitAsync(cancellationToken);
                return new IssueConfirmOutcome(false, "Недостаточно баллов для выдачи.",
                    locked.DailyStock.ProductId, locked.DailyStock.Product.Name);
            }

            locked.User.Balance -= price;

            var issuance = new Issuance
            {
                ReservationId = locked.Id,
                UserId = locked.UserId,
                ProductId = locked.DailyStock.ProductId,
                ConfirmedBy = staffUserId,
                IssuedAt = now,
                MoscowDate = clock.MoscowToday,
                Status = IssuanceStatus.Issued
            };

            context.Issuances.Add(issuance);

            var stock = locked.DailyStock;
            if (stock.Reserved > 0)
            {
                stock.Reserved -= 1;
            }

            stock.Issued += 1;
            locked.Status = ReservationStatus.Completed;
            locked.User.PrizeIssued = true;

            audit.Add(staffUserId, "ConfirmIssuance", nameof(Issuance), issuance.Id, "Issued", "Issued", null);

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new IssueConfirmOutcome(true, "Выдано.", locked.DailyStock.ProductId, locked.DailyStock.Product.Name);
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

    public async Task CancelActiveReservationAsync(int staffUserId, string bookingCode, string reason, CancellationToken cancellationToken = default)
    {
        var code = bookingPayload.Parse(bookingCode) ?? string.Empty;
        var reservation = await context.Reservations
            .Include(r => r.DailyStock)
            .FirstOrDefaultAsync(r => r.BookingCode == code, cancellationToken)
            ?? throw new NotFoundException(nameof(Reservation), bookingCode);

        if (reservation.Status != ReservationStatus.Active)
        {
            throw new DomainException("Бронь уже обработана.", "reservation_already_processed");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Не указана причина отмены.", "forbidden");
        }

        var now = clock.UtcNow;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var locked = await context.Reservations
                .Include(r => r.DailyStock)
                .Include(r => r.Issuance)
                .FirstOrDefaultAsync(r => r.Id == reservation.Id, cancellationToken);

            if (locked is null || locked.Status != ReservationStatus.Active)
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("Бронь уже обработана.", "reservation_already_processed");
            }

            if (locked.Issuance is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("Выдача уже оформлена — отмена невозможна.", "reservation_already_processed");
            }

            locked.Status = ReservationStatus.Cancelled;
            locked.CancelledAt = now;
            locked.CancelledByUserId = staffUserId;
            locked.CancellationReason = reason;
            if (locked.DailyStock.Reserved > 0)
            {
                locked.DailyStock.Reserved -= 1;
            }

            audit.Add(staffUserId, "CancelActiveReservation", nameof(Reservation), locked.Id, "Active", "Cancelled", reason);

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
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

    public async Task ReverseIssuanceAsync(int administratorUserId, int issuanceId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Не указана причина реверса.", "forbidden");
        }

        var now = clock.UtcNow;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var issuance = await context.Issuances
                .Include(i => i.Reservation)
                .ThenInclude(r => r.DailyStock)
                .ThenInclude(d => d.Product)
                .ThenInclude(p => p.ProductType)
                .Include(i => i.User)
                .FirstOrDefaultAsync(i => i.Id == issuanceId, cancellationToken)
                ?? throw new NotFoundException(nameof(Issuance), issuanceId);

            if (issuance.Status != IssuanceStatus.Issued)
            {
                await transaction.CommitAsync(cancellationToken);
                throw new DomainException("Выдача уже обработана (реверс невозможен).", "reservation_already_processed");
            }

            issuance.Status = IssuanceStatus.Reversed;
            issuance.ReversedAt = now;
            issuance.ReversedBy = administratorUserId;
            issuance.ReversalReason = reason;

            var stock = issuance.Reservation.DailyStock;
            if (stock.Issued > 0)
            {
                stock.Issued -= 1;
            }

            var res = issuance.Reservation;
            res.Status = ReservationStatus.Cancelled;
            res.CancelledAt = now;
            res.CancelledByUserId = administratorUserId;
            res.CancellationReason = reason;
            if (res.DailyStock.Reserved > 0)
            {
                res.DailyStock.Reserved -= 1; // освобождаем остаток, если ещё зарезервирован
            }

            var user = issuance.User;

            // Возвращаем списанные за подарок баллы (цена = RequiredLevel типа товара).
            user.Balance += issuance.Reservation.DailyStock.Product.ProductType.RequiredLevel;

            var hasOtherActiveIssuance = await context.Issuances
                .AnyAsync(i => i.UserId == user.Id && i.Id != issuance.Id && i.Status == IssuanceStatus.Issued, cancellationToken);
            if (!hasOtherActiveIssuance)
            {
                user.PrizeIssued = false;
            }

            audit.Add(administratorUserId, "ReverseIssuance", nameof(Issuance), issuance.Id, $"{issuance.Status}|Issued", "Reversed", reason);

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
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

    private static string StatusMessage(ReservationStatus status) => status switch
    {
        ReservationStatus.Completed => "Подарок уже выдан.",
        ReservationStatus.Expired => "Бронь истекла.",
        ReservationStatus.Cancelled => "Бронь отменена.",
        _ => "Бронь недоступна."
    };
}