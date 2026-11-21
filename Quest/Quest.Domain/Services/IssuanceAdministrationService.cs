using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

/// <summary>Запросы по броням и выдачам для админ-бота. Читает напрямую, переиспользуя парсер кода брони.</summary>
public sealed class IssuanceAdministrationService(
    QuestContext context,
    IBookingQrPayloadBuilder bookingPayload) : IIssuanceAdministrationService
{
    public async Task<IReadOnlyList<ReservationViewDto>> GetActiveReservationsAsync(CancellationToken ct)
    {
        return await context.Reservations
            .AsNoTracking()
            .Include(r => r.DailyStock).ThenInclude(d => d.Product).ThenInclude(p => p.ProductType)
            .Include(r => r.User)
            .Where(r => r.Status == ReservationStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => ToReservationView(r, r.DailyStock.Product.ProductType.RequiredLevel))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<IssuanceViewDto>> GetRecentIssuancesAsync(int take, CancellationToken ct)
    {
        var recent = await context.Issuances
            .AsNoTracking()
            .Include(i => i.Product)
            .Include(i => i.User)
            .OrderByDescending(i => i.IssuedAt)
            .Take(take)
            .ToListAsync(ct);

        return recent
            .Select(i => new IssuanceViewDto(
                i.Id,
                i.ReservationId,
                i.User.VkId,
                i.ProductId,
                i.Product.Name,
                i.IssuedAt,
                i.Status.ToString(),
                i.ReversedAt))
            .ToList();
    }

    public async Task<IReadOnlyList<ReservationViewDto>> SearchReservationsAsync(string bookingCode, CancellationToken ct)
    {
        var code = bookingPayload.Parse(bookingCode);
        if (string.IsNullOrWhiteSpace(code))
        {
            return [];
        }

        var rows = await context.Reservations
            .AsNoTracking()
            .Include(r => r.DailyStock).ThenInclude(d => d.Product).ThenInclude(p => p.ProductType)
            .Include(r => r.User)
            .Where(r => r.BookingCode == code)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        return rows.Select(r => ToReservationView(r, r.DailyStock.Product.ProductType.RequiredLevel)).ToList();
    }

    private static ReservationViewDto ToReservationView(Reservation r, int paymentPoints) =>
        new(
            r.Id,
            r.BookingCode,
            r.User.VkId,
            r.DailyStock.ProductId,
            r.DailyStock.Product.Name,
            r.MoscowDate,
            r.CreatedAt,
            r.ExpiresAt,
            r.Status.ToString(),
            paymentPoints);
}