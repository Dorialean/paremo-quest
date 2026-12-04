import type { Session } from './AuthContext';

/**
 * Постоянное хранение сессии браузерного игрока.
 *
 * Используем localStorage (а не sessionStorage), чтобы игрок не логинился заново
 * при перезагрузке вкладки. Все обращения обёрнуты в try/catch: в iOS Safari
 * приватный режим и ограничения webview могут бросать исключение при доступе.
 */
const SESSION_STORAGE_KEY = 'pq.session';

export function loadPersistedSession(): Session | null {
    try {
        const raw = window.localStorage.getItem(SESSION_STORAGE_KEY);
        if (!raw) {
            return null;
        }
        const parsed = JSON.parse(raw) as Partial<Session>;
        if (typeof parsed?.accessToken !== 'string' || parsed.accessToken === '') {
            return null;
        }
        return {
            accessToken: parsed.accessToken,
            expiresAt: typeof parsed.expiresAt === 'string' ? parsed.expiresAt : '',
            userId: typeof parsed.userId === 'number' ? parsed.userId : 0,
            vkUserId: typeof parsed.vkUserId === 'number' ? parsed.vkUserId : 0,
            balance: typeof parsed.balance === 'number' ? parsed.balance : 0,
            isNewUser: false,
            registeredAt: typeof parsed.registeredAt === 'string' ? parsed.registeredAt : '',
            kind: parsed.kind === 'guest' ? 'guest' : 'vk',
            profileSlug: typeof parsed.profileSlug === 'string' ? parsed.profileSlug : undefined,
        };
    } catch {
        return null;
    }
}

export function savePersistedSession(session: Session): void {
    try {
        window.localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    } catch {
        // localStorage недоступен — сессия живёт только в памяти вкладки.
    }
}

export function clearPersistedSession(): void {
    try {
        window.localStorage.removeItem(SESSION_STORAGE_KEY);
    } catch {
        // игнорируем
    }
}
