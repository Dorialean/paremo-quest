/**
 * Обработка qrToken: извлекаем из query-параметра (?qr=...), храним в
 * sessionStorage до завершения авторизации, после — обрабатываем и удаляем.
 */
const PENDING_QR_KEY = 'pq.pendingQrToken';

/** Достаёт qrToken из URL (?qr=...). */
export function extractQrTokenFromUrl(): string | null {
    if (typeof window === 'undefined') {
        return null;
    }
    const params = new URLSearchParams(window.location.search);
    const value = params.get('qr') ?? params.get('qrToken');
    return value && value.trim() !== '' ? value.trim() : null;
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