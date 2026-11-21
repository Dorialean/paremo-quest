using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Services;
using Testcontainers.PostgreSql;

namespace Quest.Tests.Integrations;

public sealed class AccrualServiceIntegrationTests : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private QuestContext _context = null!;

    public async Task InitializeAsync()
    {
        (_context, _container) = await TestDb.CreateAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _container.DisposeAsync();
    }

    private async Task<(User User, QrCode Qr)> SeedAsync(string activityName, int activityTypeName, int points)
    {
        var zone = new Zone { Name = "Zone", Order = 1 };
        _context.Zones.Add(zone);
        await _context.SaveChangesAsync();

        var activityType = new ActivityType
        {
            Name = activityTypeName switch
            {
                3 => "Purchase",
                2 => "Hvatayka",
                _ => "Single"
            },
            MaxTotalPoints = activityTypeName == 3 ? 8 : null
        };
        _context.ActivityTypes.Add(activityType);
        await _context.SaveChangesAsync();

        var activity = new Activity
        {
            ZoneId = zone.Id,
            ActivityTypeId = activityType.Id,
            Name = activityName,
            Points = points,
            Enabled = true
        };
        _context.Activities.Add(activity);
        await _context.SaveChangesAsync();

        var qr = new QrCode { ActivityId = activity.Id, Token = Guid.NewGuid().ToString("N"), Enabled = true };
        _context.QrCodes.Add(qr);
        await _context.SaveChangesAsync();

        var user = new User { VkId = 1000L, RegisteredAt = DateTime.UtcNow, Balance = 0 };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return (user, qr);
    }

    [Fact]
    public async Task AccrueAsync_Should_AwardPointsOnce_When_SameQrScannedTwice()
    {
        // Arrange
        var (user, qr) = await SeedAsync("Фотокуб, сторона 1", activityTypeName: 4, points: 2);
        var service = new AccrualService(_context);

        // Act
        var first = await service.AccrueAsync(user.Id, qr.Token);
        var second = await service.AccrueAsync(user.Id, qr.Token);

        // Assert
        first.Success.Should().BeTrue();
        first.PointsAwarded.Should().Be(2);
        second.Success.Should().BeFalse();
        second.Message.Should().Contain("уже начислены");
        (await _context.Users.FirstAsync(u => u.Id == user.Id)).Balance.Should().Be(2);
    }

    [Fact]
    public async Task AccrueAsync_Should_ApplyPurchaseCap_When_BothQrsScanned()
    {
        // Arrange
        var zone = new Zone { Name = "Zone", Order = 1 };
        _context.Zones.Add(zone);
        var purchase = new ActivityType { Name = "Purchase", MaxTotalPoints = 8 };
        _context.ActivityTypes.Add(purchase);
        await _context.SaveChangesAsync();

        var one = new Activity { ZoneId = zone.Id, ActivityTypeId = purchase.Id, Name = "1 игрушка", Points = 4, Enabled = true };
        var two = new Activity { ZoneId = zone.Id, ActivityTypeId = purchase.Id, Name = "2+ игрушки", Points = 8, Enabled = true };
        _context.Activities.AddRange(one, two);
        await _context.SaveChangesAsync();

        var qrOne = new QrCode { ActivityId = one.Id, Token = Guid.NewGuid().ToString("N"), Enabled = true };
        var qrTwo = new QrCode { ActivityId = two.Id, Token = Guid.NewGuid().ToString("N"), Enabled = true };
        _context.QrCodes.AddRange(qrOne, qrTwo);

        var user = new User { VkId = 2000L, RegisteredAt = DateTime.UtcNow, Balance = 0 };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var service = new AccrualService(_context);

        // Act
        var first = await service.AccrueAsync(user.Id, qrOne.Token);
        var second = await service.AccrueAsync(user.Id, qrTwo.Token);

        // Assert
        first.PointsAwarded.Should().Be(4);
        second.PointsAwarded.Should().Be(4); // только доначисление до лимита 8
        (await _context.Users.FirstAsync(u => u.Id == user.Id)).Balance.Should().Be(8);
    }

    [Fact]
    public async Task AccrueAsync_Should_NotAward_When_HvataykaFailureThenSuccess()
    {
        // Arrange
        var zone = new Zone { Name = "Zone", Order = 1 };
        _context.Zones.Add(zone);
        var hvatayka = new ActivityType { Name = "Hvatayka", MaxTotalPoints = null };
        _context.ActivityTypes.Add(hvatayka);
        await _context.SaveChangesAsync();

        var fail = new Activity { ZoneId = zone.Id, ActivityTypeId = hvatayka.Id, Name = "Неудача", Points = 0, Enabled = true };
        var success = new Activity { ZoneId = zone.Id, ActivityTypeId = hvatayka.Id, Name = "Успех", Points = 10, Enabled = true };
        _context.Activities.AddRange(fail, success);
        await _context.SaveChangesAsync();

        var qrFail = new QrCode { ActivityId = fail.Id, Token = Guid.NewGuid().ToString("N"), Enabled = true };
        var qrSuccess = new QrCode { ActivityId = success.Id, Token = Guid.NewGuid().ToString("N"), Enabled = true };
        _context.QrCodes.AddRange(qrFail, qrSuccess);

        var user = new User { VkId = 3000L, RegisteredAt = DateTime.UtcNow, Balance = 0 };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var service = new AccrualService(_context);

        // Act
        var failure = await service.AccrueAsync(user.Id, qrFail.Token);
        var successAfter = await service.AccrueAsync(user.Id, qrSuccess.Token);

        // Assert
        failure.Success.Should().BeTrue();
        successAfter.Success.Should().BeFalse();
        successAfter.Message.Should().Contain("уже учтена");
        (await _context.Users.FirstAsync(u => u.Id == user.Id)).Balance.Should().Be(0);
    }
}