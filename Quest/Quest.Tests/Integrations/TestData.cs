using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Services;
using Quest.Tests.Helpers;

namespace Quest.Tests.Integrations;

/// <summary>Помощник посева данных для интеграционных тестов.
/// Роли и типы активностей уже присутствуют через миграции (HasData),
/// поэтому здесь создаются только user/product/zone/activity/qr/stock.</summary>
public static class TestData
{
    private static readonly IBookingQrPayloadBuilder Payload = new BookingQrPayloadBuilder();

    public static string BuildBookingPayload(string bookingCode) => Payload.Build(bookingCode);

    public static async Task<User> SeedUserAsync(QuestContext ctx, long vkId, int balance = 0, FakeClock? clock = null)
    {
        var user = new User
        {
            VkId = vkId,
            RegisteredAt = (clock?.UtcNow ?? DateTime.UtcNow),
            Balance = balance,
            PrizeIssued = false
        };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();
        return user;
    }

    /// <summary>Создаёт зону + тип активности (если ещё нет) + активность + QR-код.</summary>
    public static async Task<(Zone Zone, ActivityType Type, Activity Activity, QrCode Qr)> SeedActivityAsync(
        QuestContext ctx,
        string typeCode,
        string activityName,
        int points,
        string? exclusiveGroupKey = null,
        string zoneName = "Zone")
    {
        var zone = new Zone { Name = zoneName, Order = 1 };
        ctx.Zones.Add(zone);
        await ctx.SaveChangesAsync();

        var type = await ctx.ActivityTypes.FirstOrDefaultAsync(t => t.Code == typeCode);
        if (type is null)
        {
            type = new ActivityType
            {
                Name = typeCode,
                Code = typeCode,
                MaxTotalPoints = typeCode == "purchase" ? 8 : null
            };
            ctx.ActivityTypes.Add(type);
            await ctx.SaveChangesAsync();
        }

        var activity = new Activity
        {
            ZoneId = zone.Id,
            ActivityTypeId = type.Id,
            Name = activityName,
            Points = points,
            Enabled = true,
            ExclusiveGroupKey = exclusiveGroupKey
        };
        ctx.Activities.Add(activity);
        await ctx.SaveChangesAsync();

        var qr = new QrCode
        {
            ActivityId = activity.Id,
            Token = Guid.NewGuid().ToString("N"),
            Enabled = true
        };
        ctx.QrCodes.Add(qr);
        await ctx.SaveChangesAsync();

        return (zone, type, activity, qr);
    }

    /// <summary>Создаёт продукт (тип + продукт) и дневной остаток на указанную дату.</summary>
    public static async Task<(Product Product, DailyStock Stock)> SeedProductAndStockAsync(
        QuestContext ctx,
        DateOnly date,
        int quota,
        string productName = "Бутылка",
        int requiredLevel = 1)
    {
        var productType = new ProductType { Name = $"Тип-{productName}", RequiredLevel = requiredLevel };
        ctx.ProductTypes.Add(productType);
        await ctx.SaveChangesAsync();

        var product = new Product
        {
            Name = productName,
            Sku = Guid.NewGuid().ToString("N"),
            ProductTypeId = productType.Id
        };
        ctx.Products.Add(product);
        await ctx.SaveChangesAsync();

        var stock = new DailyStock
        {
            ProductId = product.Id,
            Date = date,
            Quota = quota,
            Reserved = 0,
            Issued = 0
        };
        ctx.DailyStocks.Add(stock);
        await ctx.SaveChangesAsync();

        return (product, stock);
    }

    /// <summary>Создаёт бронь напрямую в БД с заданным ExpiresAt (для тестов истечения).</summary>
    public static async Task<Reservation> SeedPendingReservationAsync(
        QuestContext ctx,
        int userId,
        int dailyStockId,
        DateTime expiresAt,
        DateOnly moscowDate)
    {
        var reservation = new Reservation
        {
            UserId = userId,
            DailyStockId = dailyStockId,
            BookingCode = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            CreatedAt = expiresAt.Subtract(TimeSpan.FromMinutes(15)),
            ExpiresAt = expiresAt,
            MoscowDate = moscowDate,
            Status = ReservationStatus.Active
        };
        ctx.Reservations.Add(reservation);
        await ctx.SaveChangesAsync();

        // Учитываем бронь в остатке.
        var stock = await ctx.DailyStocks.FindAsync(dailyStockId);
        if (stock is not null)
        {
            stock.Reserved += 1;
            await ctx.SaveChangesAsync();
        }

        return reservation;
    }
}