import { createContext } from 'react';
import type { ApiError } from '../api/types';

export interface Session {
    accessToken: string;
    expiresAt: string;
    userId: number;
    vkUserId: number;
    balance: number;
    isNewUser: boolean;
    registeredAt: string;
}

export type AuthPhase = 'idle' | 'initializing' | 'authenticated' | 'unauthenticated' | 'error';

export interface AuthContextValue {
    phase: AuthPhase;
    session: Session | null;
    error: ApiError | null;
    /** Повторный запуск регистрации (по свежим launch params). */
    login: () => Promise<void>;
    /** Сброс к исходному состоянию (например, при logout). */
    reset: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);