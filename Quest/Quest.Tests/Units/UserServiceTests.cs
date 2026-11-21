using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Services;

namespace Quest.Tests.Units;

public sealed class UserServiceTests
{
    private static QuestContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<QuestContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new QuestContext(options);
    }

    [Fact]
    public async Task GetOrCreateAsync_Should_CreateUserOnce_When_VkIdIsNew()
    {
        // Arrange
        await using var ctx = CreateContext();
        var service = new UserService(ctx);

        // Act
        var (first, isNewFirst) = await service.GetOrCreateAsync(111L);
        var (second, isNewSecond) = await service.GetOrCreateAsync(111L);

        // Assert
        first.Id.Should().Be(second.Id);
        isNewFirst.Should().BeTrue();
        isNewSecond.Should().BeFalse();
        ctx.Users.Count().Should().Be(1);
    }
}