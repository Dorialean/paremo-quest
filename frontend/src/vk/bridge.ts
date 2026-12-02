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

type RawCodeReaderResponse = {
    code_data?: string;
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

/** Результат открытия нативного сканера. */
export type CodeReaderResult =
    | { status: 'ok'; code: string }
    /** Пользователь закрыл сканер — это не ошибка, показывать нечего. */
    | { status: 'cancelled' }
    /** Метод недоступен (вне клиента VK / старая версия). */
    | { status: 'unsupported'; details: string }
    /** Реальная ошибка: нет доступа к камере, отказ, внутренний сбой. */
    | { status: 'error'; details: string };

/**
 * Открывает нативный QR-сканер VK поверх Mini App.
 *
 * Преимущество перед deep-link: пользователь не покидает приложение, и мы
 * гарантированно получаем содержимое QR в JS (без редиректов m.vk.ru/...).
 *
 * Возвращает структурированный результат вместо «тихого» null — на iOS
 * важно показать причину (например, запрет доступа к камере в настройках).
 */
export async function openCodeReaderDetailed(): Promise<CodeReaderResult> {
    try {
        const data = (await bridge.send('VKWebAppOpenCodeReader')) as RawCodeReaderResponse;
        const code = typeof data?.code_data === 'string' ? data.code_data.trim() : '';
        if (code === '') {
            return { status: 'cancelled' };
        }
        return { status: 'ok', code };
    } catch (error) {
        const details = describeError(error);
        if (isUnsupported(details)) {
            return { status: 'unsupported', details };
        }
        if (isCancelled(details)) {
            return { status: 'cancelled' };
        }
        return { status: 'error', details };
    }
}

/**
 * Упрощённая обёртка (обратная совместимость): код или null.
 * Для UI используйте {@link openCodeReaderDetailed} — там есть причина отказа.
 */
export async function openCodeReader(): Promise<string | null> {
    const result = await openCodeReaderDetailed();
    return result.status === 'ok' ? result.code : null;
}

/**
 * Открывает нативный просмотрщик изображений ВКонтакте (свайпы между фото,
 * зум пальцами). `images` — полные URL.
 *
 * Возвращает `false`, если метод недоступен (вне клиента VK / старая версия),
 * чтобы вызывающая сторона могла показать запасной вариант.
 */
export async function showImages(images: string[], startIndex = 0): Promise<boolean> {
    if (images.length === 0) {
        return false;
    }
    try {
        await bridge.send('VKWebAppShowImages', {
            images,
            start_index: Math.min(Math.max(startIndex, 0), images.length - 1),
        });
        return true;
    } catch {
        return false;
    }
}

/** Сериализует ошибку VK Bridge в читаемую строку для диагностики. */
export function describeError(error: unknown): string {
    if (error == null) {
        return 'unknown';
    }
    if (typeof error === 'string') {
        return error;
    }
    try {
        return JSON.stringify(error);
    } catch {
        return String(error);
    }
}

function isUnsupported(details: string): boolean {
    return /not supported|client is not|method is not supported|unsupported/i.test(details);
}

function isCancelled(details: string): boolean {
    return /cancel|closed|user closed/i.test(details);
}

/**
 * Восстанавливает исходную подписанную строку launch params из URL.
 *
 * VK в iframe/webview добавляет параметры запуска прямо в query-строку
 * (`?vk_app_id=...&vk_user_id=...&...&sign=...`) — по отдельности, а не одним
 * блобом. Ключевой момент: значения НЕЛЬЗЯ декодировать — бэкенд сам парсит
 * строку (HttpUtility.ParseQueryString) и декодирует. Поэтому отдаём СЫРУЮ
 * query-строку как есть (без decodeURIComponent), чтобы избежать двойного
 * декодирования и расхождения подписи (invalid_vk_signature).
 *
 * Бэкенд из полученной строки берёт только известные ему ключи подписи
 * (vk_app_id, vk_user_id, vk_ts, vk_language, vk_platform, vk_ref,
 * vk_is_app_user, vk_are_notifications_enabled) + sign, поэтому лишние
 * параметры (например, `qr`) не мешают — их он игнорирует.
 */
export function extractLaunchParamsFromUrl(): string | null {
    if (typeof window === 'undefined') {
        return null;
    }
    const search = window.location.search;
    if (!search || search.length <= 1) {
        return null;
    }

    const params = new URLSearchParams(search);

    // 1) Явные блобы (некоторые режимы VK кладут строку целиком).
    const blob = params.get('vk_launch_params') ?? params.get('launch_params');
    if (blob && blob.trim() !== '') {
        return blob.trim();
    }

    // 2) Сырая query-строка без ведущего '?'. Требуем наличие sign и vk_user_id,
    // иначе это не валидные параметры запуска (например, открыли вне VK).
    const hasSign = params.has('sign');
    const hasUserId = params.has('vk_user_id');
    if (!hasSign || !hasUserId) {
        return null;
    }

    return search.replace(/^\?/, '');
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