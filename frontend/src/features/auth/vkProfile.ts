/**
 * Нормализация введённого профиля ВК — зеркало бэкендного VkProfileNormalizer.
 *
 * Очищаем ввод от пробелов, протокола, поддоменов m./www., доменов vk.com/vk.ru,
 * «собачки» и query/hash, извлекая чистый идентификатор профиля:
 *   " https://vk.com/durov "        -> "durov"
 *   "vk.ru/id208170360?w=wall"     -> "id208170360"
 *   "@durov"                       -> "durov"
 *
 * Возвращает null, если ввод пустой, короче 2 символов или содержит недопустимые
 * символы. Это же значение уходит на бэкенд полем `profile`.
 */
export function normalizeVkProfile(input: string): string | null {
    if (!input) {
        return null;
    }

    let value = input.trim().toLowerCase();

    // Любая схема (http://, https://, custom://).
    value = value.replace(/^[a-z][a-z0-9+.-]*:\/\//, '');

    // Ведущие слеши и поддомены m./www.
    value = value.replace(/^\/+/, '');
    value = value.replace(/^(m|www)\./, '');

    // Домены ВК с путём или без.
    value = value.replace(/^(vk\.com|vk\.ru|vk\.me|vkontakte\.ru)(\/|$)/, '');

    // Ведущая «собачка».
    value = value.replace(/^@+/, '');

    // Отрезаем query/hash и хвостовые слеши.
    value = value.split(/[?#]/)[0] ?? '';
    value = value.replace(/^\/+|\/+$/g, '').trim();

    if (value.length < 2) {
        return null;
    }

    // Допускаем только короткие имена и числовые id ВК.
    if (!/^[a-z0-9_]{2,64}$/.test(value)) {
        return null;
    }

    return value;
}
