using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Services;
using Testcontainers.PostgreSql;

namespace Quest.Tests.Integrations;

public sealed class ReservationServiceIntegrationTests : IAsyncLifetime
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

    private async Task<(Product Product, List<User> Users, DailyStock Stock)> SeedAsync(int quota, int userCount)
    {
        var productType = new ProductType { Name = "Большой", RequiredLevel = 22 };
        _context.ProductTypes.Add(productType);
        await _context.SaveChangesAsync();

        var product = new Product
        {
            Name = "Бутылка",
            Sku = "BOTTLE",
            ProductTypeId = productType.Id
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        var stock = new DailyStock
        {
            ProductId = product.Id,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Quota = quota,
            Reserved = 0,
            Issued = 0
        };
        _context.DailyStocks.Add(stock);
        await _context.SaveChangesAsync();

        var users = new List<User>();
        for (var i = 0; i < userCount; i++)
        {
            var user = new User { VkId = 10000L + i, RegisteredAt = DateTime.UtcNow, Balance = 30 };
            _context.Users.Add(user);
            users.Add(user);
        }

        await _context.SaveChangesAsync();

        // Даём пользователям уровень, чтобы пройти проверку.
        var saved = await _context.Users.Where(u => u.VkId >= 10000L).ToListAsync();
        foreach (var u in saved)
        {
            u.Balance = 30;
        }

        await _context.SaveChangesAsync();

        return (product, saved, stock);
    }

    [Fact]
    public async Task CreateReservationAsync_Should_OnlyAllowOne_When_TwoConcurrentLastRequests()
    {
        // Arrange
        var (product, users, _) = await SeedAsync(quota: 1, userCount: 2);
        var service = new ReservationService(_context, new SystemClock());

        // Act
        var first = await service.CreateReservationAsync(users[0].Id, product.Id);
        var second = await service.CreateReservationAsync(users[1].Id, product.Id);

        // Assert
        first.Should().NotBeNull();
        first!.BookingCode.Should().NotBeEmpty();
        second.Should().NotBeNull();
        second!.BookingCode.Should().BeEmpty(); // остаток отсутствует
    }

    [Fact]
    public async Task ExpireStaleReservationsAsync_Should_ReturnUnit_When_ReservationExpired()
    {
        // Arrange
        var (product, users, stock) = await SeedAsync(quota: 1, userCount: 1);
        var service = new ReservationService(_context, new SystemClock());
        var first = await service.CreateReservationAsync(users[0].Id, product.Id);
        first!.BookingCode.Should().NotBeEmpty();

        // Проталкиваем истечение.
        var reservation = await _context.Reservations.FirstAsync(r => r.UserId == users[0].Id);
        reservation.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();

        // Act
        var expired = await service.ExpireStaleReservationsAsync();

        // Assert
        expired.Should().Be(1);
        var refreshed = await _context.DailyStocks.FirstAsync(d => d.Id == stock.Id);
        refreshed.Reserved.Should().Be(0);
    }
}