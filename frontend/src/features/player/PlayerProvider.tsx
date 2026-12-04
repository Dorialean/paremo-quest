import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { getMe } from '../../api/players';
import type { ApiError, PlayerResponse } from '../../api/types';
import { useAuth } from '../../auth';

type LoadState = 'loading' | 'ready' | 'error';

interface PlayerContextValue {
    state: LoadState;
    player: PlayerResponse | null;
    error: ApiError | null;
    reload: () => void;
}

const PlayerContext = createContext<PlayerContextValue | null>(null);

/**
 * Загружает профиль игрока один раз после авторизации и отдаёт его
 * Hero-блоку, «Заданиям» и магазину, чтобы баланс на экране был один и тот же
 * и обновлялся после сканирования QR.
 */
export function PlayerProvider({ children }: { children: ReactNode }) {
    // Перезагружаем профиль при смене токена (например, после авто-перелогина
    // на 401), иначе можно остаться с ошибкой под старым токеном.
    const { session } = useAuth();
    const accessToken = session?.accessToken ?? null;

    const [state, setState] = useState<LoadState>('loading');
    const [player, setPlayer] = useState<PlayerResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const load = useCallback(async () => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setState('loading');
        setError(null);

        try {
            const data = await getMe(controller.signal);
            setPlayer(data);
            setState('ready');
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                return;
            }
            setError(err as ApiError);
            setState('error');
        }
    }, []);

    useEffect(() => {
        if (!accessToken) {
            return;
        }
        void load();
        return () => abortRef.current?.abort();
    }, [load, accessToken]);

    const reload = useCallback(() => {
        void load();
    }, [load]);

    return (
        <PlayerContext.Provider value={{ state, player, error, reload }}>{children}</PlayerContext.Provider>
    );
}

export function usePlayer(): PlayerContextValue {
    const context = useContext(PlayerContext);
    if (!context) {
        throw new Error('usePlayer must be used within PlayerProvider');
    }
    return context;
}
