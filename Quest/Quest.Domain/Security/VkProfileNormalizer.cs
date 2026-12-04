using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Quest.Domain.Security;

/// <summary>
/// Нормализация введённого профиля ВКонтакте и детерминированное получение VkId
/// для браузерных (гостевых) игроков.
///
/// Схему БД не меняем: <see cref="Quest.Dal.Contexts.Quest.Entities.User.VkId"/>
/// остаётся BIGINT NOT NULL. Для гостей используем отрицательный диапазон
/// (реальные VK id всегда положительные), вычисляемый из хэша профиля —
/// поэтому повторный вход с тем же профилем находит ту же запись.
/// </summary>
public static partial class VkProfileNormalizer
{
    // Разрешённый набор символов для «короткого» имени/id ВК.
    [GeneratedRegex("^[a-z0-9_]{2,64}$", RegexOptions.Compiled)]
    private static partial Regex SlugRegex();

    [GeneratedRegex("^id(\\d{1,19})$", RegexOptions.Compiled)]
    private static partial Regex NumericIdRegex();

    /// <summary>
    /// Извлекает чистый идентификатор профиля из произвольного ввода:
    /// "https://vk.com/durov", "vk.ru/id208170360", "@durov", " durov " → "durov"/"id208170360".
    /// Возвращает null, если ввод пустой, короче 2 символов или содержит недопустимые символы.
    /// </summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var value = input.Trim().ToLowerInvariant();

        // Протокол (http://, https://, любые схемы).
        value = Regex.Replace(value, "^[a-z][a-z0-9+.-]*://", string.Empty);

        // Ведущие слеши и поддомены m./www.
        value = value.TrimStart('/');
        value = Regex.Replace(value, "^(m|www)\\.", string.Empty);

        // Домены ВК с путём и без.
        value = Regex.Replace(value, "^(vk\\.com|vk\\.ru|vk\\.me|vkontakte\\.ru|m\\.vk\\.com|m\\.vk\\.ru)(/|$)", string.Empty);

        // Ведущая «собачка».
        value = value.TrimStart('@');

        // Отрезаем query/hash и хвостовые слеши.
        value = value.Split('?', '#')[0];
        value = value.Trim().Trim('/');

        if (value.Length < 2 || !SlugRegex().IsMatch(value))
        {
            return null;
        }

        return value;
    }

    /// <summary>
    /// Детерминированный VkId для гостевого профиля.
    /// Для "id123456" возвращает положительный 123456 — так браузерный игрок
    /// совпадает с тем же пользователем, вошедшим через клиент ВК.
    /// Для остальных — отрицательное число из SHA-256 хэша профиля.
    /// </summary>
    public static long ResolveGuestVkId(string normalizedSlug)
    {
        var numeric = NumericIdRegex().Match(normalizedSlug);
        if (numeric.Success && long.TryParse(numeric.Groups[1].Value, out var parsed) && parsed > 0)
        {
            return parsed;
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("vkg:" + normalizedSlug));
        var raw = BitConverter.ToInt64(hash, 0);

        // Не допускаем 0 и переполнение при отрицании long.MinValue.
        var magnitude = raw == long.MinValue ? long.MaxValue : Math.Abs(raw);
        if (magnitude == 0)
        {
            magnitude = 1;
        }

        return -magnitude;
    }
}
