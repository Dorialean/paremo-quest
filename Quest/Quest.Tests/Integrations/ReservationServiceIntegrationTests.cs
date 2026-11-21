using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;
using Quest.Domain.Services;
using Quest.Tests.Helpers;

namespace Quest.Tests.Integrations;

public sealed class ReservationServiceIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestDatabase _db = new();
    private readonly FakeClock _clock = new();

    public async Task InitializeAsync()
    {
        await _db.InitializeAsync();
        _clock.UtcNow = DateTime.UtcNow;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static ReservationService CreateService(QuestContext ctx, IClock clock) =>
        new(ctx, clock, new AuditService(ctx, clock));

    // -----------------------------------------------------------------------------
    // 1) quota=1, два пользователя, два параллельных контекста -> ровно одна Active бронь.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task CreateReservation_SingleUnitTwoUsersConcurrently_ExactlyOneActive()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int productId;
        int userIdA;
        int userIdB;
        await using (var seedCtx = _db.CreateContext())
        {
            var (product, _) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 1);
            productId = product.Id;
            var userA = await TestData.SeedUserAsync(seedCtx, 10000, balance: 30);
            var userB = await TestData.SeedUserAsync(seedCtx, 10001, balance: 30);
            userIdA = userA.Id;
            userIdB = userB.Id;
        }

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, _clock);
            var serviceB = CreateService(ctxB, _clock);

            var results = await Task.WhenAll(
                serviceA.CreateReservationAsync(userIdA, productId),
                serviceB.CreateReservationAsync(userIdB, productId));

            var successful = results.Where(r => !string.IsNullOrEmpty(r?.BookingCode)).ToList();
            successful.Should().HaveCount(1);
        }

        await using var checkCtx = _db.CreateContext();
        (await checkCtx.Reservations.CountAsync(r => r.Status == ReservationStatus.Active)).Should().Be(1);
        var stock = await checkCtx.DailyStocks.SingleAsync();
        stock.Reserved.Should().Be(1);
    }

    // -----------------------------------------------------------------------------
    // 2) Один пользователь не может иметь две активные брони.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task CreateReservation_SecondActiveForSameUser_Throws_ActiveReservationExists()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int productId;
        int userId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (product, _) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 5);
            productId = product.Id;
            var user = await TestData.SeedUserAsync(seedCtx, 20000, balance: 30);
            userId = user.Id;
        }

        await using var ctx = _db.CreateContext();
        var service = CreateService(ctx, _clock);
        var first = await service.CreateReservationAsync(userId, productId);
        first!.BookingCode.Should().NotBeEmpty();

        var act = async () => await service.CreateReservationAsync(userId, productId);
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "active_reservation_exists");
    }

    // -----------------------------------------------------------------------------
    // 3) Истечение возвращает Reserved и позволяет сделать новую бронь позже.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ExpireIfNeeded_ReturnsUnit_AndLetsNewReservation()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int productId;
        int dailyStockId;
        int userId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (product, stock) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 1);
            productId = product.Id;
            dailyStockId = stock.Id;
            var user = await TestData.SeedUserAsync(seedCtx, 30000, balance: 30);
            userId = user.Id;
        }

        // Создаём броню напрямую в прошлом.
        int expiryResId;
        await using (var seedCtx = _db.CreateContext())
        {
            var past = await TestData.SeedPendingReservationAsync(
                seedCtx, userId, dailyStockId, _clock.UtcNow.AddMinutes(-1), _clock.MoscowToday);
            expiryResId = past.Id;
        }

        await using var ctx = _db.CreateContext();
        var service = CreateService(ctx, _clock);

        // Истекаем.
        await service.ExpireIfNeededAsync(expiryResId);

        // Reserved вернулся.
        (await ctx.DailyStocks.Where(d => d.Id == dailyStockId).Select(d => d.Reserved).SingleAsync()).Should().Be(0);
        (await ctx.Reservations.Where(r => r.Id == expiryResId).Select(r => r.Status).SingleAsync())
            .Should().Be(ReservationStatus.Expired);

        // Теперь можно сделать новую бронь.
        var later = await service.CreateReservationAsync(userId, productId);
        later!.BookingCode.Should().NotBeEmpty();
    }

    // -----------------------------------------------------------------------------
    // 4) Два параллельных процесса истечения не освобождают одну единицу дважды.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ExpireIfNeeded_ConcurrentTwoContexts_ReturnsUnitOnce()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int dailyStockId;
        int userId;
        int resId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, seededStock) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 3);
            dailyStockId = seededStock.Id;
            var user = await TestData.SeedUserAsync(seedCtx, 40000, balance: 30);
            userId = user.Id;
            var res = await TestData.SeedPendingReservationAsync(
                seedCtx, userId, dailyStockId, _clock.UtcNow.AddMinutes(-1), _clock.MoscowToday);
            resId = res.Id;
        }

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, _clock);
            var serviceB = CreateService(ctxB, _clock);

            await Task.WhenAll(
                serviceA.ExpireIfNeededAsync(resId),
                serviceB.ExpireIfNeededAsync(resId));
        }

        await using var checkCtx = _db.CreateContext();
        var stock = await checkCtx.DailyStocks.SingleAsync(d => d.Id == dailyStockId);
        stock.Reserved.Should().Be(0); // декремент ровно один раз
        (await checkCtx.Reservations.Where(r => r.Id == resId).Select(r => r.Status).SingleAsync())
            .Should().Be(ReservationStatus.Expired);
    }

    // -----------------------------------------------------------------------------
    // 5) Следующий день по Москве использует квоту нового дня.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task CreateReservation_UsesNextMoscowDayQuota()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int productId;
        int userId;
        var today = _clock.MoscowToday;
        var tomorrow = today.AddDays(1);

        await using (var seedCtx = _db.CreateContext())
        {
            var (product, _) = await TestData.SeedProductAndStockAsync(seedCtx, today, quota: 0);
            productId = product.Id;
            // Вчерашняя квота исчерпана; завтрашняя — 1.
            await TestData.SeedProductAndStockAsync(seedCtx, tomorrow, quota: 1); // создаёт новый продукт
            var user = await TestData.SeedUserAsync(seedCtx, 50000, balance: 30);
            userId = user.Id;
        }

        // Time still "today" — no stock available.
        await using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx, _clock);
            var res = await service.CreateReservationAsync(userId, productId);
            res!.BookingCode.Should().BeEmpty(); // сегодня квоты нет
        }

        // Переходим на следующий день.
        _clock.Advance(TimeSpan.FromDays(1));

        await using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx, _clock);
            var res = await service.CreateReservationAsync(userId, productId);
            res!.BookingCode.Should().NotBeEmpty();

            // Бронь привязана к остатку на завтрашний день.
            var stockId = res.DailyStockId;
            (await ctx.DailyStocks.Where(d => d.Id == stockId).Select(d => d.Date).SingleAsync()).Should().Be(tomorrow);
        }

        await using var checkCtx = _db.CreateContext();
        var stock = await checkCtx.DailyStocks.SingleOrDefaultAsync(d => d.Date == tomorrow && d.ProductId == productId);
        stock.Should().NotBeNull();
        stock!.Reserved.Should().Be(1);
    }
}