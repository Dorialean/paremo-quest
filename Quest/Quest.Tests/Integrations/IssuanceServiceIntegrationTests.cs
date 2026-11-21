using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;
using Quest.Domain.Services;
using Quest.Tests.Helpers;

namespace Quest.Tests.Integrations;

public sealed class IssuanceServiceIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestDatabase _db = new();
    private readonly FakeClock _clock = new();

    public async Task InitializeAsync()
    {
        await _db.InitializeAsync();
        _clock.UtcNow = DateTime.UtcNow;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static IssuanceService CreateIssuance(QuestContext ctx, FakeClock clock) =>
        new(ctx, clock, new AuditService(ctx, clock), new BookingQrPayloadBuilder());

    /// <summary>Создаёт продукт+остаток и пользователя с активной броней; возвращает booking code.</summary>
    private async Task<(int ProductId, int UserId, string BookingCode)> SeedActiveBookingAsync(QuestContext ctx)
    {
        var (product, stock) = await TestData.SeedProductAndStockAsync(ctx, _clock.MoscowToday, quota: 2);
        var user = await TestData.SeedUserAsync(ctx, 70000, balance: 30);

        var reservation = await TestData.SeedPendingReservationAsync(
            ctx, user.Id, stock.Id, _clock.UtcNow.AddMinutes(15), _clock.MoscowToday);
        return (product.Id, user.Id, reservation.BookingCode);
    }

    /// <summary>Создаёт пользтеля-сотрудника с ролью и StaffProfile (Active).</summary>
    private async Task<(int UserId, long VkId)> SeedStaffAsync(QuestContext ctx, int roleId, long vkStart = 80000)
    {
        var user = await TestData.SeedUserAsync(ctx, vkStart, balance: 0);
        ctx.UsersToRoles.Add(new UserToRole { UserId = user.Id, RoleId = roleId });
        ctx.StaffProfiles.Add(new StaffProfile
        {
            UserId = user.Id,
            Status = StaffStatus.Active,
            CreatedAt = _clock.UtcNow
        });
        await ctx.SaveChangesAsync();
        return (user.Id, vkStart);
    }

    // -----------------------------------------------------------------------------
    // 1) Два одновременных ConfirmAsync на одной активной брони -> ровно одна Issuance.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ConfirmAsync_ConcurrentTwoContexts_SingleIssuanceCreated()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        string bookingCode;
        int userId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, playerId, code) = await SeedActiveBookingAsync(seedCtx);
            bookingCode = code;
            userId = playerId;
            var (staffId, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff);
            _ = staffId;
        }

        string payload = TestData.BuildBookingPayload(bookingCode);

        int issuanceStaffId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (staffId, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff, vkStart: 80001);
            issuanceStaffId = staffId;
        }

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateIssuance(ctxA, _clock);
            var serviceB = CreateIssuance(ctxB, _clock);

            var results = await Task.WhenAll(
                serviceA.ConfirmAsync(issuanceStaffId, payload),
                serviceB.ConfirmAsync(issuanceStaffId, payload));

            // Ровно один успешный; второй — определённый бизнес-результат (не 500).
            results.Count(r => r.Success).Should().Be(1);
            results.All(r => r.Message.Length > 0).Should().BeTrue();
        }

        await using var checkCtx = _db.CreateContext();
        var issuance = await checkCtx.Issuances.Include(i => i.Reservation).SingleAsync();
        issuance.ReservationId.Should().Be((await checkCtx.Reservations.SingleAsync(r => r.UserId == userId)).Id);
    }

    // -----------------------------------------------------------------------------
    // 2) Повторный Confirm с тем же booking code -> уже обработано (refusal).
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ConfirmAsync_ReconfirmSameCode_ReturnsAlreadyProcessed()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        string bookingCode;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, code) = await SeedActiveBookingAsync(seedCtx);
            bookingCode = code;
            var (staffId, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff);
            _ = staffId;
        }

        string payload = TestData.BuildBookingPayload(bookingCode);

        int issuanceStaffId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (staffId, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff);
            issuanceStaffId = staffId;
        }

        await using var ctx = _db.CreateContext();
        var service = CreateIssuance(ctx, _clock);
        var first = await service.ConfirmAsync(issuanceStaffId, payload);
        first.Success.Should().BeTrue();

        var second = await service.ConfirmAsync(issuanceStaffId, payload);
        second.Success.Should().BeFalse();

        (await ctx.Issuances.CountAsync()).Should().Be(1);
    }

    // -----------------------------------------------------------------------------
    // 3) Истёкшая бронь не выдаётся (returns refusal + Reserved released).
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ConfirmAsync_ExpiredReservation_RefusalAndUnitReleased()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int stockId;
        int userId;
        string bookingCode;
        await using (var seedCtx = _db.CreateContext())
        {
            var (product, stock) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 1);
            stockId = stock.Id;
            var user = await TestData.SeedUserAsync(seedCtx, 90000, balance: 30);
            userId = user.Id;
            // Бронь в прошлом.
            var res = await TestData.SeedPendingReservationAsync(
                seedCtx, user.Id, stock.Id, _clock.UtcNow.AddMinutes(-1), _clock.MoscowToday);
            bookingCode = res.BookingCode;
        }

        var issuanceStaff = await SeedStaffAsync_Outer(RoleIds.IssuanceStaff);
        string payload = TestData.BuildBookingPayload(bookingCode);

        await using var ctx = _db.CreateContext();
        var service = CreateIssuance(ctx, _clock);
        var outcome = await service.ConfirmAsync(issuanceStaff, payload);

        outcome.Success.Should().BeFalse();
        outcome.Message.Should().Contain("истекла");

        (await ctx.Issuances.CountAsync()).Should().Be(0);
        (await ctx.DailyStocks.Where(d => d.Id == stockId).Select(d => d.Reserved).SingleAsync()).Should().Be(0);
        (await ctx.Reservations.Where(r => r.UserId == userId).Select(r => r.Status).SingleAsync())
            .Should().Be(ReservationStatus.Expired);
    }

    private async Task<int> SeedStaffAsync_Outer(int roleId)
    {
        await using var seedCtx = _db.CreateContext();
        var (staffId, _) = await SeedStaffAsync(seedCtx, roleId, vkStart: 80004);
        return staffId;
    }

    // -----------------------------------------------------------------------------
    // 4) Zone staff (роль 2) не проходит роль выдачи (forbidden) — через StaffAccessService.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task StaffAccess_ZoneStaffCannotConfirmIssuance()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        await using var seedCtx = _db.CreateContext();
        var (_, zoneStaffVk) = await SeedStaffAsync(seedCtx, RoleIds.ZoneStaff, vkStart: 81000);
        // Issuance staff может.
        var (_, issuanceVk) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff, vkStart: 81001);

        await using var checkCtx = _db.CreateContext();
        var access = new StaffAccessService(checkCtx);

        var zoneForbidden = async () => await access.RequireRoleAsync(
            zoneStaffVk, new[] { RoleIds.IssuanceStaff, RoleIds.Administrator }, CancellationToken.None);
        await zoneForbidden.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "forbidden");

        var issuanceAllowed = await access.RequireRoleAsync(
            issuanceVk, new[] { RoleIds.IssuanceStaff, RoleIds.Administrator }, CancellationToken.None);
        issuanceAllowed.Should().NotBeNull();
    }

    // -----------------------------------------------------------------------------
    // 5) Issuance staff может отменить активную бронь с причиной; единица возвращается.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task CancelActiveReservation_ByIssuanceStaff_ReturnsUnit()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int stockId;
        string bookingCode;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, stock) = await TestData.SeedProductAndStockAsync(seedCtx, _clock.MoscowToday, quota: 1);
            stockId = stock.Id;
            var user = await TestData.SeedUserAsync(seedCtx, 82000, balance: 30);
            var res = await TestData.SeedPendingReservationAsync(
                seedCtx, user.Id, stock.Id, _clock.UtcNow.AddMinutes(15), _clock.MoscowToday);
            bookingCode = res.BookingCode;
        }

        int staffId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (id, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff, vkStart: 82001);
            staffId = id;
        }

        await using var ctx = _db.CreateContext();
        var service = CreateIssuance(ctx, _clock);
        await service.CancelActiveReservationAsync(staffId, bookingCode, "Ошибка сотрудника");

        (await ctx.Reservations.Where(r => r.BookingCode == bookingCode).Select(r => r.Status).SingleAsync())
            .Should().Be(ReservationStatus.Cancelled);
        (await ctx.DailyStocks.Where(d => d.Id == stockId).Select(d => d.Reserved).SingleAsync()).Should().Be(0);
    }

    // -----------------------------------------------------------------------------
    // 6) Issuance staff не может отменить завершённый (уже выданный) реверс.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task CancelActiveReservation_AlreadyProcessed_Throws()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        string bookingCode;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, code) = await SeedActiveBookingAsync(seedCtx);
            bookingCode = code;
        }

        int staffId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (id, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff, vkStart: 83001);
            staffId = id;
        }

        // Сначала выдаём.
        await using (var ctx = _db.CreateContext())
        {
            var service = CreateIssuance(ctx, _clock);
            var confirm = await service.ConfirmAsync(staffId, TestData.BuildBookingPayload(bookingCode));
            confirm.Success.Should().BeTrue();
        }

        // Затем пробуем отменить — уже обработано.
        await using var ctx2 = _db.CreateContext();
        var service2 = CreateIssuance(ctx2, _clock);
        var act = async () => await service2.CancelActiveReservationAsync(staffId, bookingCode, "Причина");
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "reservation_already_processed");
    }

    // -----------------------------------------------------------------------------
    // 7) Администратор может реверснуть выданную бронь.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task ReverseIssuance_ByAdmin_ReversesAndResetsCounters()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        string bookingCode;
        int userId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, playerId, code) = await SeedActiveBookingAsync(seedCtx);
            bookingCode = code;
            userId = playerId;
        }

        int staffId;
        int adminId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (id, _) = await SeedStaffAsync(seedCtx, RoleIds.IssuanceStaff, vkStart: 84001);
            staffId = id;
            var (adm, _) = await SeedStaffAsync(seedCtx, RoleIds.Administrator, vkStart: 84002);
            adminId = adm;
        }

        // Выдаём.
        int issuanceId;
        await using (var ctx = _db.CreateContext())
        {
            var service = CreateIssuance(ctx, _clock);
            var confirm = await service.ConfirmAsync(staffId, TestData.BuildBookingPayload(bookingCode));
            confirm.Success.Should().BeTrue();
        }

        // Смотрим состояние после выдачи.
        int issuedCount;
        await using (var ctx = _db.CreateContext())
        {
            issuanceId = await ctx.Issuances.Select(i => i.Id).SingleAsync();
            issuedCount = await ctx.DailyStocks.SumAsync(d => d.Issued);
            issuedCount.Should().Be(1);
        }

        // Реверс.
        await using var revCtx = _db.CreateContext();
        var revService = CreateIssuance(revCtx, _clock);
        await revService.ReverseIssuanceAsync(adminId, issuanceId, "Ошибочная выдача");

        await using var checkCtx = _db.CreateContext();
        var issuance = await checkCtx.Issuances.SingleAsync(i => i.Id == issuanceId);
        issuance.Status.Should().Be(IssuanceStatus.Reversed);
        issuance.ReversedBy.Should().Be(adminId);
        (await checkCtx.DailyStocks.SumAsync(d => d.Issued)).Should().Be(0);
        (await checkCtx.Users.Where(u => u.Id == userId).Select(u => u.PrizeIssued).SingleAsync()).Should().BeFalse();
        (await checkCtx.Reservations.Where(r => r.Id == issuance.ReservationId).Select(r => r.Status).SingleAsync())
            .Should().Be(ReservationStatus.Cancelled);
    }
}