import bridge from '@vkontakte/vk-bridge';

/**
 * Обёртка над VK Bridge. Инициализацию и чтение launch params выносим сюда,
 * чтобы упростить тестирование и подмену поведения вне клиента ВКонтакте.
 */

export interface LaunchParams {
    /** Подписанная строка запуска (исходный `launch_params` из URL). */
    raw: string;
    vkUserId: number | null;
    vkAppId: number | null;
    isGroup: boolean;
    areNotificationsEnabled: boolean;
    isFavorite: boolean;
}

type RawGetLaunchParamsResponse = {
    launch_params?: string;
    vk_user_id?: string | number;
    vk_app_id?: string | number;
    is_group?: boolean | string | number;
    are_notifications_enabled?: boolean | string | number;
    is_favorite?: boolean | string | number;
    [key: string]: unknown;
};

/** Вызывается при старте приложения, подготавливает VK Bridge. */
export async function initVkBridge(): Promise<void> {
    await bridge.send('VKWebAppInit');
}

/**
 * Получает подписанные параметры запуска.
 * Возвращает исходную строку `raw` для проверки подписи на бэкенде.
 */
export async function getLaunchParams(): Promise<LaunchParams> {
    const data = (await bridge.send('VKWebAppGetLaunchParams')) as RawGetLaunchParamsResponse;

    return {
        raw: typeof data?.launch_params === 'string' ? data.launch_params : '',
        vkUserId: numericOrNull(data?.vk_user_id),
        vkAppId: numericOrNull(data?.vk_app_id),
        isGroup: boolOr(data?.is_group),
        areNotificationsEnabled: boolOr(data?.are_notifications_enabled),
        isFavorite: boolOr(data?.is_favorite),
    };
}

/**
 * Восстанавливает исходную подписанную строку launch params из URL.
 *
 * VK в iframe/webview добавляет параметры запуска прямо в query-строку
 * (`?vk_app_id=...&vk_user_id=...&...&sign=...`) — по отдельности, а не одним
 * блобом. Поэтому сначала ищем явные блобы, а если их нет — собираем строку из
 * известных ключей VK (именно те, что бэкенд использует при проверке подписи:
 * vk_app_id, vk_are_notifications_enabled, vk_is_app_user, vk_language,
 * vk_platform, vk_ref, vk_ts, vk_user_id + sign).
 */
export function extractLaunchParamsFromUrl(): string | null {
    if (typeof window === 'undefined') {
        return null;
    }
    const params = new URLSearchParams(window.location.search);

    // 1) Явные блобы (некоторые режимы VK кладут строку целиком).
    const blob = params.get('vk_launch_params') ?? params.get('launch_params');
    if (blob && blob.trim() !== '') {
        return blob.trim();
    }

    // 2) Сборка из отдельных параметров VK. Подписываемый набор ключей
    // (см. VkAuthService.SigningKeys) + sign. Порядок не важен — бэкенд сортирует.
    const signingKeys = [
        'vk_app_id',
        'vk_are_notifications_enabled',
        'vk_is_app_user',
        'vk_language',
        'vk_platform',
        'vk_ref',
        'vk_ts',
        'vk_user_id',
    ];

    const sign = params.get('sign');
    const parts: string[] = [];
    for (const key of signingKeys) {
        const value = params.get(key);
        if (value !== null) {
            parts.push(`${key}=${value}`);
        }
    }

    // Без sign и vk_user_id это не валидные параметры запуска.
    if (!sign || !params.get('vk_user_id')) {
        return null;
    }

    parts.push(`sign=${sign}`);
    return parts.join('&');
}

function numericOrNull(value: unknown): number | null {
    if (typeof value === 'number' && Number.isFinite(value)) {
        return value;
    }
    if (typeof value === 'string' && value.trim() !== '') {
        const parsed = Number(value);
        return Number.isFinite(parsed) ? parsed : null;
    }
    return null;
}

function boolOr(value: unknown): boolean {
    if (value === true || value === 1 || value === '1') {
        return true;
    }
    if (value === false || value === 0 || value === '0' || value === 'false') {
        return false;
    }
    return Boolean(value);
}