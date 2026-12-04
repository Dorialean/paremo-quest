import { createContext } from 'react';
import type { ApiError } from '../api/types';

export type SessionKind = 'vk' | 'guest';

export interface Session {
    accessToken: string;
    expiresAt: string;
    userId: number;
    vkUserId: number;
    balance: number;
    isNewUser: boolean;
    registeredAt: string;
    /** Как игрок вошёл: через клиент ВК или по ссылке/нику профиля в браузере. */
    kind?: SessionKind;
    /** Нормализованный профиль ВК для браузерного входа (для показа и «Выйти»). */
    profileSlug?: string;
}

export type AuthPhase = 'idle' | 'initializing' | 'authenticated' | 'unauthenticated' | 'error';

export interface AuthContextValue {
    phase: AuthPhase;
    session: Session | null;
    error: ApiError | null;
    /** Повторная регистрация через клиент ВК (по свежим launch params). */
    login: () => Promise<void>;
    /** Вход браузерного игрока по ссылке/нику профиля ВК. */
    loginGuest: (profile: string) => Promise<void>;
    /** Сброс к исходному состоянию (например, при logout). */
    reset: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);