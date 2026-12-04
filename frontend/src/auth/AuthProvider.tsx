import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { register, registerGuest } from '../api/auth';
import { setAccessToken, setUnauthorizedHandler } from '../api/client';
import type { ApiError } from '../api/types';
import { initVkBridge } from '../vk/bridge';
import { resolveRawLaunchParams } from './launchParams';
import {
    clearPersistedSession,
    loadPersistedSession,
    savePersistedSession,
} from './browserSession';
import { AuthContext, type AuthContextValue, type AuthPhase, type Session } from './AuthContext';

/**
 * Держит JWT в памяти; сессию сохраняем в localStorage (с try/catch — iOS Safari
 * в приватном режиме может запрещать доступ). Подпись launch params проверяет
 * бэкенд; vkUserId нигде не используется как доказательство аутентификации.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
    const [phase, setPhase] = useState<AuthPhase>('idle');
    const [session, setSession] = useState<Session | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const loginAttemptRef = useRef<Promise<void> | null>(null);

    const applySession = useCallback((next: Session) => {
        setSession(next);
        setAccessToken(next.accessToken);
        savePersistedSession(next);
        window.__PAREVO_AUTHED__ = true;
        setPhase('authenticated');
        setError(null);
    }, []);

    const proceedWithoutVk = useCallback(() => {
        // Нет валидных параметров запуска и сохранённой сессии — показываем
        // экран браузерного входа (обычный Safari/Chrome, ссылка https://paremo.ru).
        setAccessToken(null);
        setPhase('unauthenticated');
    }, []);

    const login = useCallback(async (): Promise<void> => {
        // Защита от гонки: один запуск регистрации одновременно.
        if (loginAttemptRef.current) {
            return loginAttemptRef.current;
        }

        const attempt = (async () => {
            setPhase('initializing');
            setError(null);

            try {
                // Ограничиваем ожидание: вне клиента ВК bridge.send может не
                // разрешиться никогда, и браузерный игрок застрянет на спиннере.
                await Promise.race([initVkBridge(), delay(1500)]);
            } catch {
                // Вне клиента VK Bridge может быть недоступен; продолжаем через URL.
            }

            // resolveRawLaunchParams тоже ходит в Bridge
            // (VKWebAppGetLaunchParams) и вне клиента ВК может не резолвиться
            // никогда — ограничиваем ожидание, иначе застрянем на спиннере.
            const raw = await Promise.race([
                resolveRawLaunchParams().catch(() => null),
                timeoutNull(2000),
            ]);
            if (!raw) {
                proceedWithoutVk();
                return;
            }

            try {
                const response = await register(raw);
                applySession({
                    accessToken: response.accessToken,
                    expiresAt: response.expiresAt,
                    userId: response.userId,
                    vkUserId: response.vkUserId,
                    balance: response.balance,
                    isNewUser: response.isNewUser,
                    registeredAt: response.registeredAt,
                    kind: 'vk',
                });
            } catch (err) {
                if (isAbortLike(err)) {
                    return;
                }
                // Подпись/параметры не прошли — не блокируем браузерный вход.
                proceedWithoutVk();
            }
        })();

        loginAttemptRef.current = attempt;
        try {
            await attempt;
        } finally {
            loginAttemptRef.current = null;
        }
    }, [applySession, proceedWithoutVk]);

    const loginGuest = useCallback(
        async (profile: string): Promise<void> => {
            setPhase('initializing');
            setError(null);
            try {
                const response = await registerGuest(profile);
                applySession({
                    accessToken: response.accessToken,
                    expiresAt: response.expiresAt,
                    userId: response.userId,
                    vkUserId: response.vkUserId,
                    balance: response.balance,
                    isNewUser: response.isNewUser,
                    registeredAt: response.registeredAt,
                    kind: 'guest',
                    profileSlug: profile,
                });
            } catch (err) {
                const apiError = err as ApiError;
                setError(apiError);
                setAccessToken(null);
                setPhase('unauthenticated');
                throw err;
            }
        },
        [applySession],
    );

    const reset = useCallback(() => {
        setSession(null);
        setAccessToken(null);
        setError(null);
        setPhase('unauthenticated');
        window.__PAREVO_AUTHED__ = false;
        clearPersistedSession();
    }, []);

    // При 401 — повторная регистрация. Гостю по профилю, ВК-игроку по launch params.
    useEffect(() => {
        setUnauthorizedHandler(() => {
            const persisted = loadPersistedSession();
            if (persisted?.kind === 'guest' && persisted.profileSlug) {
                void loginGuest(persisted.profileSlug);
            } else {
                void login();
            }
        });
        return () => setUnauthorizedHandler(null);
    }, [login, loginGuest]);

    // Автологин при монтировании: сначала сохранённая сессия, затем VK.
    useEffect(() => {
        const persisted = loadPersistedSession();
        if (persisted && isSessionFresh(persisted.expiresAt)) {
            applySession(persisted);
            return;
        }

        // Просроченную сессию стираем и пробуем обычный (VK) вход.
        if (persisted) {
            clearPersistedSession();
        }
        void login();
    }, [applySession, login]);

    const value = useMemo<AuthContextValue>(
        () => ({ phase, session, error, login, loginGuest, reset }),
        [phase, session, error, login, loginGuest, reset],
    );

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

function isAbortLike(err: unknown): boolean {
    return err instanceof DOMException && err.name === 'AbortError';
}

function delay(ms: number): Promise<void> {
    return new Promise((resolve) => {
        window.setTimeout(resolve, ms);
    });
}

/** Резолвится null через ms — для ограничения «висящих» вызовов Bridge. */
function timeoutNull(ms: number): Promise<null> {
    return delay(ms).then(() => null);
}

function isSessionFresh(expiresAt: string): boolean {
    if (!expiresAt) {
        return false;
    }
    const timestamp = Date.parse(expiresAt);
    if (Number.isNaN(timestamp)) {
        return false;
    }
    // Небольшой запас, чтобы не работать «на последней секунде».
    return timestamp - Date.now() > 60_000;
}
