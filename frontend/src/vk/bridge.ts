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
 * Восстанавливает исходную строку launch params из URL (вне клиента VK, для
 * разработки). Возвращает null, если параметра нет.
 */
export function extractLaunchParamsFromUrl(): string | null {
    if (typeof window === 'undefined') {
        return null;
    }
    const params = new URLSearchParams(window.location.search);
    return params.get('vk_launch_params') ?? params.get('launch_params');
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