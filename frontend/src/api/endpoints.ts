/**
 * Маршруты совпадают с Quest/Quest.Api/ApiEndpoints.cs.
 * Базовый хост подставляется из клиентской сборки (VITE_API_URL).
 */
const API_BASE = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '');

export function buildUrl(path: string): string {
    return `${API_BASE}${path}`;
}

export const endpoints = {
    auth: {
        register: buildUrl('/api/auth/register'),
        guest: buildUrl('/api/auth/guest'),
    },
    players: {
        me: buildUrl('/api/players/me'),
    },
    activities: {
        scan: buildUrl('/api/activities/scan'),
        available: buildUrl('/api/activities'),
    },
    products: {
        getAll: buildUrl('/api/products'),
    },
    reservations: {
        create: buildUrl('/api/reservations'),
        mine: buildUrl('/api/reservations/me'),
    },
} as const;