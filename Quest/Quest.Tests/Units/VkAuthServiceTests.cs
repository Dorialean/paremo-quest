using System.Security.Cryptography;
using System.Text;
using System.Web;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Quest.Common.Configurations;
using Quest.Domain.Exceptions;
using Quest.Domain.Services;

namespace Quest.Tests.Units;

public sealed class VkAuthServiceTests
{
    private const string Secret = "super-secret";
    private const int AppId = 123;

    private static VkAuthService CreateService(
        bool isDevelopment,
        bool allowUnsigned = false,
        string secret = Secret,
        int appId = AppId)
    {
        var options = Options.Create(new VkOptions
        {
            AppId = appId,
            Secret = secret,
            IsDevelopment = isDevelopment,
            AllowUnsignedLaunchParams = allowUnsigned
        });

        return new VkAuthService(
            options,
            new TestHostEnvironment(isDevelopment),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<VkAuthService>.Instance);
    }

    // --- Existing tests (kept) ---

    [Fact]
    public void VerifyLaunchParams_Should_ReturnIdentity_When_DevelopmentMode()
    {
        var service = CreateService(isDevelopment: true, allowUnsigned: true);
        var launchParams = $"vk_user_id=999&vk_app_id={AppId}";

        var identity = service.VerifyLaunchParams(launchParams);

        identity.VkUserId.Should().Be(999L);
    }

    [Fact]
    public void VerifyLaunchParams_Should_Throw_When_SignatureInvalid()
    {
        var service = CreateService(isDevelopment: false);
        var launchParams = $"vk_user_id=42&vk_app_id={AppId}&sign=deadbeef";

        var act = () => service.VerifyLaunchParams(launchParams);

        act.Should().Throw<VkAuthException>();
    }

    [Fact]
    public void VerifyLaunchParams_Should_Throw_When_QueryMissingVkUserId()
    {
        var service = CreateService(isDevelopment: false);
        var launchParams = $"other=1&vk_app_id={AppId}&sign=abc";

        var act = () => service.VerifyLaunchParams(launchParams);

        act.Should().Throw<VkAuthException>();
    }

    // --- New: valid launch params (computed real signature) returns identity ---

    [Fact]
    public void VerifyLaunchParams_ValidSignature_ReturnsIdentity()
    {
        var service = CreateService(isDevelopment: false);
        var launchParams = Sign(new Dictionary<string, string>
        {
            ["vk_user_id"] = "555",
            ["vk_app_id"] = AppId.ToString(),
            ["vk_is_app_user"] = "1"
        }, Secret);

        var identity = service.VerifyLaunchParams(launchParams);

        identity.VkUserId.Should().Be(555L);
        identity.AppId.Should().Be(AppId);
    }

    // --- New: wrong app id throws ---

    [Fact]
    public void VerifyLaunchParams_WrongAppId_Throws()
    {
        var service = CreateService(isDevelopment: false, appId: AppId);
        var launchParams = Sign(new Dictionary<string, string>
        {
            ["vk_user_id"] = "555",
            ["vk_app_id"] = "999999"
        }, Secret);

        var act = () => service.VerifyLaunchParams(launchParams);

        act.Should().Throw<VkAuthException>();
    }

    // --- New: tampered vk_user_id (signature doesn't match) throws ---

    [Fact]
    public void VerifyLaunchParams_TamperedUserId_Throws()
    {
        var service = CreateService(isDevelopment: false);

        // Подписываем с vk_user_id=555, затем меняем значение параметра (подпись не сойдётся).
        var signed = Sign(new Dictionary<string, string>
        {
            ["vk_user_id"] = "555",
            ["vk_app_id"] = AppId.ToString()
        }, Secret);

        var tampered = signed.Replace("vk_user_id=555", "vk_user_id=666");

        var act = () => service.VerifyLaunchParams(tampered);

        act.Should().Throw<VkAuthException>()
            .Where(e => e.Message.Contains("signature", StringComparison.OrdinalIgnoreCase));
    }

    // --- New: AllowUnsignedLaunchParams=false in production rejects unsigned ---

    [Fact]
    public void VerifyLaunchParams_ProductionWithAllowUnsignedFalse_RejectsUnsigned()
    {
        var service = CreateService(isDevelopment: false, allowUnsigned: false);
        var launchParams = $"vk_user_id=555&vk_app_id={AppId}";

        var act = () => service.VerifyLaunchParams(launchParams);

        // Development-non signed, but Production: sign required -> missing sign.
        act.Should().Throw<VkAuthException>();
    }

    // --- Helper: computes base64url HMAC-SHA256 signature per VK spec ---

    private static string Sign(Dictionary<string, string> parameters, string secret)
    {
        var signingKeys = new[]
        {
            "vk_app_id", "vk_are_notifications_enabled", "vk_is_app_user",
            "vk_language", "vk_platform", "vk_ref", "vk_ts", "vk_user_id"
        };

        var message = parameters
            .Where(kvp => signingKeys.Contains(kvp.Key))
            // VK omits "=0" for these two booleans when signing.
            .Where(kvp => kvp.Key is not ("vk_are_notifications_enabled" or "vk_is_app_user") || kvp.Value == "1")
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => $"{kvp.Key}={kvp.Value}");

        var query = string.Join("&", message);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(query));
        var sign = Convert.ToBase64String(hash)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        var urlEncoded = string.Join("&", parameters
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => $"{kvp.Key}={HttpUtility.UrlEncode(kvp.Value)}"));

        return $"{urlEncoded}&sign={HttpUtility.UrlEncode(sign)}";
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public TestHostEnvironment(bool isDevelopment) =>
            EnvironmentName = isDevelopment ? "Development" : "Production";

        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}