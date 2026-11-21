using System.Security.Cryptography;
using System.Text;
using System.Web;
using Microsoft.Extensions.Options;
using Quest.Common.Configurations;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

/// <summary>Проверка подписи параметров запуска VK Mini App по схеме:
/// 1) извлекаются все параметры query, подписанные секретом приложения;
/// 2) vk_user_id берётся только из параметров запуска, а не из произвольного поля.</summary>
public sealed class VkAuthService : IVkAuthService
{
    private readonly VkOptions _options;

    public VkAuthService(IOptions<VkOptions> options)
    {
        _options = options.Value;
    }

    public Task<long> VerifyAndGetVkUserIdAsync(
        int appId,
        long vkUserId,
        string? sign,
        string? queryString,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // В development-режиме (секрет не настроен) пропускаем строгую проверку подписи,
        // но всё равно принимаем только переданный vk_user_id.
        if (_options.IsDevelopment)
        {
            return Task.FromResult(vkUserId);
        }

        if (_options.AppId != appId)
        {
            throw new VkAuthException("Application id does not match.");
        }

        if (string.IsNullOrWhiteSpace(_options.Secret))
        {
            throw new VkAuthException("Vk secret is not configured.");
        }

        if (string.IsNullOrWhiteSpace(sign) || string.IsNullOrWhiteSpace(queryString))
        {
            throw new VkAuthException("Missing required launch parameters.");
        }

        var parameters = ParseQuery(queryString);

        // vk_user_id обязательно должно быть среди подписанных параметров запуска.
        if (!parameters.TryGetValue("vk_user_id", out var signedVkId)
            || !long.TryParse(signedVkId, out var signedUserId))
        {
            throw new VkAuthException("vk_user_id is missing in launch parameters.");
        }

        var expected = ComputeSign(parameters, _options.Secret);
        var actual = HttpUtility.UrlDecode(sign);

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(actual)))
        {
            throw new VkAuthException("Launch signature is invalid.");
        }

        // Принимаем только тот vk_user_id, который был подписан.
        return Task.FromResult(signedUserId == vkUserId ? vkUserId : signedUserId);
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

    private static string ComputeSign(IDictionary<string, string> parameters, string secret)
    {
        var values = parameters
            .Where(kvp => !string.Equals(kvp.Key, "sign", StringComparison.Ordinal))
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => $"{kvp.Key}={kvp.Value}")
            .ToList();

        var joined = string.Join("&", values);
        var signParams = $"{joined}{secret}";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(signParams));
        var hex = Convert.ToHexString(hash).ToLowerInvariant();

        // ВК собирает hex-символы на нечётных позициях (индексы 1,3,...,63) — 32 символа,
        // затем интерпретирует их как ASCII-строку и кодирует в Base64.
        var odd = new char[32];
        for (var i = 0; i < 32; i++)
        {
            odd[i] = hex[i * 2 + 1];
        }

        var oddStr = new string(odd);
        return Convert.ToBase64String(Encoding.ASCII.GetBytes(oddStr));
    }
}