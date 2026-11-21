import { extractLaunchParamsFromUrl, getLaunchParams } from '../vk/bridge';

/**
 * Получает ИСХОДНУЮ подписанную строку launch params для отправки на бэкенд.
 * В клиенте VK берётся строка из VKWebAppGetLaunchParams. Вне VK (dev) —
 * из query-параметра как запасной вариант.
 *
 * Важно: vkUserId нигде не считается доказательством аутентификации —
 * бэкенд проверяет подпись launch params.
 */
export async function resolveRawLaunchParams(): Promise<string | null> {
    try {
        const params = await getLaunchParams();
        if (params.raw.trim() !== '') {
            return params.raw;
        }
    } catch {
        // Bridge может быть недоступен вне клиента VK.
    }

    return extractLaunchParamsFromUrl();
}