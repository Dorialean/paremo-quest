/**
 * Обработка qrToken: извлекаем из query-параметра (?qr=...), храним в
 * sessionStorage до завершения авторизации, после — обрабатываем и удаляем.
 */
const PENDING_QR_KEY = 'pq.pendingQrToken';

/**
 * Достаёт qrToken из URL. Поддерживаем два источника:
 * - hash (#qr=...): так QR ведёт на https://vk.com/app<ID>#qr=<token>, и VK сохраняет hash;
 * - query (?qr=...): запасной вариант / прямая ссылка.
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