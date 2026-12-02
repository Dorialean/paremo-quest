using System.Security.Cryptography;
using System.Text;
using System.Web;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quest.Common.Configurations;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

/// <summary>Проверка подписи параметров запуска VK Mini App по официальной схеме VK:
/// 1) извлекаются параметры, подписанные секретом приложения;
/// 2) sign вычисляется как base64url(hmac_sha256(secret, query_string)),
///    где query_string — отсортированные по алфавиту ключи и значения без url-кодирования;
/// 3) vk_user_id берётся только после успешной проверки подписи.</summary>
public sealed class VkAuthService(
    IOptions<VkOptions> options,
    IHostEnvironment environment,
    ILogger<VkAuthService> logger) : IVkAuthService
{
    private const string SignParam = "sign";

    private static readonly string[] SigningKeys =
    [
        "vk_app_id",
        "vk_are_notifications_enabled",
        "vk_is_app_user",
        "vk_language",
        "vk_platform",
        "vk_ref",
        "vk_ts",
        "vk_user_id"
    ];

    private readonly VkOptions _options = options.Value;

    public VkLaunchIdentity VerifyLaunchParams(string launchParams)
    {
        var source = launchParams.TrimStart();
        // ВК отдаёт параметры запуска, возможно, с ведущим '?'.
        if (source.StartsWith('?'))
        {
            source = source[1..];
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new VkAuthException("Missing required launch parameters.");
        }

        var parameters = ParseQuery(source);

        // УРЛ-декорированный sign, который ВК кладёт в query.
        var providedSign = parameters.TryGetValue(SignParam, out var rawSign)
            ? HttpUtility.UrlDecode(rawSign)
            : null;

        // Development-only быстрый вход без подписи. В Production до этой ветки не дойти,
        // т.к. ниже выполняется строгая проверка.
        if (_options.AllowUnsignedLaunchParams && environment.IsDevelopment())
        {
            return ExtractIdentity(parameters);
        }

        if (string.IsNullOrWhiteSpace(_options.Secret))
        {
            throw new VkAuthException("Vk secret is not configured.");
        }

        if (string.IsNullOrWhiteSpace(providedSign))
        {
            throw new VkAuthException("Launch signature is missing.");
        }

        // vk_app_id проверяется ДО извлечения vk_user_id.
        if (!TryGetInt(parameters, "vk_app_id", out var appId) || appId != _options.AppId)
        {
            throw new VkAuthException("Application id does not match.");
        }

        // Подписываются только параметры из зафиксированного набора;
        // vk_are_notifications_enabled / vk_is_app_user включаются, только когда равно "1"
        // (ВК опускает "=0" записи при подписи).
        var valuesToSign = parameters
            .Where(kvp => SigningKeys.Contains(kvp.Key, StringComparer.Ordinal))
            .Where(kvp => kvp.Key is not ("vk_are_notifications_enabled" or "vk_is_app_user")
                          || kvp.Value == "1")
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => $"{kvp.Key}={kvp.Value}");

        var message = string.Join("&", valuesToSign);
        var expected = ComputeSign(message, _options.Secret);

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(providedSign)))
        {
            // Временная диагностика: показываем, что именно подписывали и с чем сравнили,
            // и какие vk_* ключи вообще пришли (без секрета!). Помогает выявить расхождение.
            logger.LogWarning(
                "VK sign mismatch. providedSign={Provided} expectedSign={Expected} signedMessage=\"{Message}\" allKeys=[{Keys}]",
                providedSign,
                expected,
                message,
                string.Join(",", parameters.Keys.OrderBy(k => k, StringComparer.Ordinal)));

            throw new VkAuthException("Launch signature is invalid.");
        }

        return ExtractIdentity(parameters);
    }

    private static VkLaunchIdentity ExtractIdentity(IReadOnlyDictionary<string, string> parameters)
    {
        // vk_user_id извлекаем только после успешной проверки подписи.
        if (!TryGetLong(parameters, "vk_user_id", out var vkUserId))
        {
            throw new VkAuthException("vk_user_id is missing in launch parameters.");
        }

        TryGetInt(parameters, "vk_app_id", out var appId);

        return new VkLaunchIdentity(vkUserId, appId);
    }

    private static string ComputeSign(string message, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));

        // base64url: '+', '/', '=' -> '-', '_', ''.
        return Convert.ToBase64String(hash)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static Dictionary<string, string> ParseQuery(string queryString)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        var parsed = HttpUtility.ParseQueryString(queryString);
        foreach (string key in parsed)
        {
            parameters[key] = parsed[key] ?? string.Empty;
        }

        return parameters;
    }

    private static bool TryGetInt(IReadOnlyDictionary<string, string> parameters, string key, out int value)
    {
        value = 0;
        return parameters.TryGetValue(key, out var raw) && int.TryParse(raw, out value);
    }

    private static bool TryGetLong(IReadOnlyDictionary<string, string> parameters, string key, out long value)
    {
        value = 0;
        return parameters.TryGetValue(key, out var raw) && long.TryParse(raw, out value);
    }
}