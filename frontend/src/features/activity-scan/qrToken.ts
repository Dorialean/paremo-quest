/**
 * Обработка qrToken: извлекаем из query-параметра (?qr=...), храним в
 * sessionStorage до завершения авторизации, после — обрабатываем и удаляем.
 */
const PENDING_QR_KEY = 'pq.pendingQrToken';

/**
 * Достаёт qrToken из URL. Поддерживаем два источника:
 * - query (?qr=...): основной — QR ведёт на https://vk.com/app<ID>?qr=<token>;
 * - hash (#qr=...): запасной — старые QR/прямые ссылки, где токен был в hash.
 *
 * Query выбран основным: если VK откроет приложение как внешнюю ссылку
 * (m.vk.ru/https://domain, напр. скан «камерой историй»), query-параметры
 * сохраняются, а hash при таком редиректе теряется.
 */
export function extractQrTokenFromUrl(): string | null {
    if (typeof window === 'undefined') {
        return null;
    }

    const fromQuery = new URLSearchParams(window.location.search);
    const queryValue = fromQuery.get('qr') ?? fromQuery.get('qrToken');
    if (queryValue && queryValue.trim() !== '') {
        return queryValue.trim();
    }

    // hash вида "#qr=token" (может быть "?qr=token" внутри hash)
    const rawHash = window.location.hash.replace(/^#/, '');
    if (rawHash) {
        const hashParams = new URLSearchParams(rawHash.startsWith('?') ? rawHash.slice(1) : rawHash);
        const hashValue = hashParams.get('qr') ?? hashParams.get('qrToken');
        if (hashValue && hashValue.trim() !== '') {
            return hashValue.trim();
        }
    }

    return null;
}

/**
 * Токен задания. Поддерживаем два формата:
 * - 32 hex — детерминированные токены из seed-миграции;
 * - 43-символьный Base64URL — токены, выдаваемые ботом/админом
 *   (QrService/ActivityAdministrationService.GenerateOpaqueToken).
 */
const TOKEN_PATTERN = /^(?:[0-9a-fA-F]{32}|[A-Za-z0-9_-]{43})$/;

/**
 * Извлекает qrToken из произвольной строки, считанной сканером VK
 * (`VKWebAppOpenCodeReader`) или иным способом.
 *
 * Поддерживаемые форматы:
 * - чистый токен: `33bff03a6257461db9c28301e6896d38`;
 * - ссылка с query: `https://vk.ru/app...?qr=<token>`;
 * - ссылка с hash: `https://vk.com/app...#qr=<token>`;
 * - параметр `qrToken` как синоним.
 *
 * Возвращает `null`, если токен не найден или строка не похожа на токен.
 */
export function tokenFromScannedText(rawText: string): string | null {
    const text = rawText.trim();
    if (text === '') {
        return null;
    }

    // 1) Голый токен.
    if (TOKEN_PATTERN.test(text)) {
        return text;
    }

    // 2) Query-параметры (в т.ч. внутри URL).
    try {
        const url = new URL(text);
        const candidate =
            url.searchParams.get('qr') ?? url.searchParams.get('qrToken');
        if (candidate && TOKEN_PATTERN.test(candidate.trim())) {
            return candidate.trim();
        }

        // 3) Hash вида "#qr=<token>" или "#?qr=<token>".
        const rawHash = url.hash.replace(/^#/, '');
        if (rawHash) {
            const hashParams = new URLSearchParams(
                rawHash.startsWith('?') ? rawHash.slice(1) : rawHash,
            );
            const hashValue = hashParams.get('qr') ?? hashParams.get('qrToken');
            if (hashValue && TOKEN_PATTERN.test(hashValue.trim())) {
                return hashValue.trim();
            }
        }
    } catch {
        // Не URL — ниже пробуем разобрать как пары ключ=значение.
    }

    // 4) Строка без схемы, но с параметрами: "vk.ru/app1?qr=<token>" / "#qr=<token>".
    const match = /[?&#]qr(?:Token)?=([A-Za-z0-9_-]{43}|[0-9a-fA-F]{32})/.exec(text);
    if (match?.[1]) {
        return match[1];
    }

    return null;
}

/** Сохраняет отложенный токен в sessionStorage. */
export function storeQrToken(token: string): void {
    try {
        window.sessionStorage.setItem(PENDING_QR_KEY, token);
    } catch {
        // sessionStorage может быть недоступен — пропускаем.
    }
}

/** Читает отложенный токен (без удаления). */
export function readQrToken(): string | null {
    try {
        const value = window.sessionStorage.getItem(PENDING_QR_KEY);
        return value && value.trim() !== '' ? value.trim() : null;
    } catch {
        return null;
    }
}

/** Удаляет отложенный токен — вызывается только после успешной отправки. */
export function clearQrToken(): void {
    try {
        window.sessionStorage.removeItem(PENDING_QR_KEY);
    } catch {
        // игнорируем
    }
}