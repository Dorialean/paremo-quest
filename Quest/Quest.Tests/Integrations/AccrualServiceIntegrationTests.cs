using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Services;
using Quest.Tests.Helpers;

namespace Quest.Tests.Integrations;

public sealed class AccrualServiceIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlTestDatabase _db = new();

    public async Task InitializeAsync() => await _db.InitializeAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static AccrualService CreateService(QuestContext ctx, IClock clock) => new(ctx, clock);

    // -----------------------------------------------------------------------------
    // 1) Два идентичных скана QR одновременно -> только одно начисление / один балах.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task AccrueAsync_ConcurrentSameQr_TwoContexts_AwardsOnce()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        // Seed (создаём активность + QR + пользователя в отдельном context).
        int userId;
        string qrToken;
        int activityId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, _, qr) = await TestData.SeedActivityAsync(seedCtx, "single", "Фото", points: 2);
            qrToken = qr.Token;
            activityId = qr.ActivityId;
            var user = await TestData.SeedUserAsync(seedCtx, 1000);
            userId = user.Id;
        }

        var clock = new FakeClock();

        // Act: два параллельных контекста, два одинаковых скана.
        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, clock);
            var serviceB = CreateService(ctxB, clock);

            var results = await Task.WhenAll(
                serviceA.AccrueAsync(userId, qrToken),
                serviceB.AccrueAsync(userId, qrToken));

            // Assert: ровно один успех.
            results.Count(r => r.Success).Should().Be(1);
            results.Where(r => r.Success).Sum(r => r.PointsAwarded).Should().Be(2);
        }

        // Проверяем счётчики через свежий контекст (без change-tracker).
        await using var checkCtx = _db.CreateContext();
        (await checkCtx.Accruals.CountAsync(a => a.UserId == userId)).Should().Be(1);
        (await checkCtx.Accruals.CountAsync(a => a.UserId == userId && a.ActivityId == activityId)).Should().Be(1);
        (await checkCtx.Users.Where(u => u.Id == userId).Select(u => u.Balance).SingleAsync()).Should().Be(2);
    }

    // -----------------------------------------------------------------------------
    // 2) Два разных исхода claw-попытки одновременно -> только одна строка Accrual
    //    (исключающая группа ExclusiveGroupKey гарантирует уникальность).
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task AccrueAsync_ConcurrentClawOutcomes_TwoContexts_OnlyOneRecorded()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int userId;
        string qrFailToken;
        string qrSuccessToken;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, fail, qrFail) = await TestData.SeedActivityAsync(
                seedCtx, "claw", "Неудача", points: 0, exclusiveGroupKey: "claw-attempt");
            var qrSuccess = await TestData.SeedActivityAsync(
                seedCtx, "claw", "Успех", points: 10, exclusiveGroupKey: "claw-attempt");
            qrFailToken = qrFail.Token;
            qrSuccessToken = qrSuccess.Item4.Token;
            var user = await TestData.SeedUserAsync(seedCtx, 2000);
            userId = user.Id;
        }

        var clock = new FakeClock();

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, clock);
            var serviceB = CreateService(ctxB, clock);

            // Параллельно: один скан «неудача» (0 баллов), другой — «успех» (10).
            var results = await Task.WhenAll(
                serviceA.AccrueAsync(userId, qrFailToken),
                serviceB.AccrueAsync(userId, qrSuccessToken));

            // Assert: не более одного успеха и не более одной строки.
            results.Count(r => r.Success).Should().BeLessThanOrEqualTo(1);
        }

        await using var checkCtx = _db.CreateContext();
        var accruals = await checkCtx.Accruals.Where(a => a.UserId == userId).ToListAsync();
        accruals.Should().HaveCount(1);
        // Единственная зафиксированная попытка — либо успех, либо неудача, но исход взаимоисключающий.
        accruals[0].ExclusiveGroupKey.Should().Be("claw-attempt");
    }

    // -----------------------------------------------------------------------------
    // 3) Два покупочных скана одновременно -> суммарно не больше +8 за день.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task AccrueAsync_ConcurrentPurchaseQrs_TwoContexts_CapAtEight()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int userId;
        string qrOneToken;
        string qrTwoToken;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, _, qrOne) = await TestData.SeedActivityAsync(seedCtx, "purchase", "1 игрушка", points: 4);
            var (_, _, _, qrTwo) = await TestData.SeedActivityAsync(seedCtx, "purchase", "2+ игрушки", points: 8);
            qrOneToken = qrOne.Token;
            qrTwoToken = qrTwo.Token;
            var user = await TestData.SeedUserAsync(seedCtx, 3000);
            userId = user.Id;
        }

        var clock = new FakeClock();

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, clock);
            var serviceB = CreateService(ctxB, clock);

            var results = await Task.WhenAll(
                serviceA.AccrueAsync(userId, qrOneToken),
                serviceB.AccrueAsync(userId, qrTwoToken));

            // Assert: оба успешны (разные активности), но суммарно 8 (4+4, до лимита).
            results.Count(r => r.Success).Should().Be(2);
            results.Where(r => r.Success).Sum(r => r.PointsAwarded).Should().Be(8);
        }

        await using var checkCtx = _db.CreateContext();
        (await checkCtx.Users.Where(u => u.Id == userId).Select(u => u.Balance).SingleAsync()).Should().Be(8);
    }

    // -----------------------------------------------------------------------------
    // 4) Повторный скан QR с 0 баллами -> вторая строка не создаётся.
    // -----------------------------------------------------------------------------
    [SkippableFact]
    public async Task AccrueAsync_RepeatedZeroPointsScan_NoSecondAccrual()
    {
        Skip.IfNot(PostgreSqlTestDatabase.IsConnectionConfigured, "Нет строки подключения PostgreSQL.");

        int userId;
        string qrZeroToken;
        int activityId;
        await using (var seedCtx = _db.CreateContext())
        {
            var (_, _, _, qrZero) = await TestData.SeedActivityAsync(seedCtx, "photo", "Фотокуб", points: 0);
            qrZeroToken = qrZero.Token;
            activityId = qrZero.ActivityId;
            var user = await TestData.SeedUserAsync(seedCtx, 4000);
            userId = user.Id;
        }

        var clock = new FakeClock();

        await using (var ctxA = _db.CreateContext())
        await using (var ctxB = _db.CreateContext())
        {
            var serviceA = CreateService(ctxA, clock);
            var serviceB = CreateService(ctxB, clock);

            // Параллельный повторный скан одного и того же QR.
            var results = await Task.WhenAll(
                serviceA.AccrueAsync(userId, qrZeroToken),
                serviceB.AccrueAsync(userId, qrZeroToken));

            // Assert: ровно один успех.
            results.Count(r => r.Success).Should().Be(1);
        }

        await using var checkCtx = _db.CreateContext();
        (await checkCtx.Accruals.CountAsync(a => a.UserId == userId && a.ActivityId == activityId)).Should().Be(1);
        (await checkCtx.Users.Where(u => u.Id == userId).Select(u => u.Balance).SingleAsync()).Should().Be(0);
    }
}