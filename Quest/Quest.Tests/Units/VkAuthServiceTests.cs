using FluentAssertions;
using Microsoft.Extensions.Options;
using Quest.Common.Configurations;
using Quest.Domain.Exceptions;
using Quest.Domain.Services;

namespace Quest.Tests.Units;

public sealed class VkAuthServiceTests
{
    private static VkAuthService CreateService(bool isDevelopment, string secret = "secret")
    {
        var options = Options.Create(new VkOptions
        {
            AppId = 123,
            Secret = secret,
            IsDevelopment = isDevelopment
        });

        return new VkAuthService(options);
    }

    [Fact]
    public async Task VerifyAndGetVkUserIdAsync_Should_ReturnVkId_When_DevelopmentMode()
    {
        // Arrange
        var service = CreateService(isDevelopment: true);

        // Act
        var result = await service.VerifyAndGetVkUserIdAsync(123, 999L, null, null);

        // Assert
        result.Should().Be(999L);
    }

    [Fact]
    public async Task VerifyAndGetVkUserIdAsync_Should_Throw_When_SignatureInvalid()
    {
        // Arrange
        var service = CreateService(isDevelopment: false);
        var query = "vk_user_id=42&sign=deadbeef";

        // Act
        var act = () => service.VerifyAndGetVkUserIdAsync(123, 42L, "bad", query);

        // Assert
        await act.Should().ThrowAsync<VkAuthException>();
    }

    [Fact]
    public async Task VerifyAndGetVkUserIdAsync_Should_Throw_When_QueryMissingVkUserId()
    {
        // Arrange
        var service = CreateService(isDevelopment: false);
        var query = "other=1&sign=abc";

        // Act
        var act = () => service.VerifyAndGetVkUserIdAsync(123, 42L, "abc", query);

        // Assert
        await act.Should().ThrowAsync<VkAuthException>();
    }
}