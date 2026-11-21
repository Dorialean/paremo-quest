import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { register } from '../api/auth';
import { setAccessToken, setUnauthorizedHandler } from '../api/client';
import type { ApiError } from '../api/types';
import { initVkBridge } from '../vk/bridge';
import { resolveRawLaunchParams } from './launchParams';
import { AuthContext, type AuthContextValue, type AuthPhase, type Session } from './AuthContext';

const SESSION_STORAGE_KEY = 'pq.session';

/**
 * Держит JWT в памяти; на диск (sessionStorage) сохраняем лишь для удобства
 * перезагрузки. ВАЖНО: vkUserId НЕ используется как доказательство
 * аутентификации — бэкенд проверяет подпись launch params.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
    const [phase, setPhase] = useState<AuthPhase>('idle');
    const [session, setSession] = useState<Session | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const loginAttemptRef = useRef<Promise<void> | null>(null);

    // Восстанавливаем сессию из sessionStorage (удобство, токен всё равно
    // продлевается при 401 через register).
    const applySession = useCallback((next: Session) => {
        setSession(next);
        setAccessToken(next.accessToken);
        try {
            window.sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(next));
        } catch {
            // sessionStorage может быть недоступен (частный режим) — это не критично.
        }
        setPhase('authenticated');
        setError(null);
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
                await initVkBridge();
            } catch {
                // Вне клиента VK Bridge может быть недоступен; продолжаем через URL.
            }

            const raw = await resolveRawLaunchParams();
            if (!raw) {
                const noParams: ApiError = {
                    status: null,
                    message: 'Не удалось получить параметры запуска ВКонтакте.',
                };
                setError(noParams);
                setPhase('error');
                return;
            }

            try {
                const response = await register(raw);
                const next: Session = {
                    accessToken: response.accessToken,
                    expiresAt: response.expiresAt,
                    userId: response.userId,
                    vkUserId: response.vkUserId,
                    balance: response.balance,
                    isNewUser: response.isNewUser,
                    registeredAt: response.registeredAt,
                };
                applySession(next);
                window.__PAREVO_AUTHED__ = true;
            } catch (err) {
                if (isAbortLike(err)) {
                    return;
                }
                const apiError = err as ApiError;
                setError(apiError);
                setAccessToken(null);
                setPhase('error');
            }
        })();

        loginAttemptRef.current = attempt;
        try {
            await attempt;
        } finally {
            loginAttemptRef.current = null;
        }
    }, [applySession]);

    const reset = useCallback(() => {
        setSession(null);
        setAccessToken(null);
        setError(null);
        setPhase('unauthenticated');
        try {
            window.sessionStorage.removeItem(SESSION_STORAGE_KEY);
        } catch {
            // игнорируем
        }
    }, []);

    // При 401 пере-выполняем регистрацию (бэкенд выдаёт свежий JWT на валидные LP).
    useEffect(() => {
        setUnauthorizedHandler(() => {
            void login();
        });
        return () => setUnauthorizedHandler(null);
    }, [login]);

    // Автологин при монтировании.
    useEffect(() => {
        void login();
    }, [login]);

    const value = useMemo<AuthContextValue>(
        () => ({ phase, session, error, login, reset }),
        [phase, session, error, login, reset],
    );

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

function isAbortLike(err: unknown): boolean {
    return err instanceof DOMException && err.name === 'AbortError';
}