import { apiRequest } from './client';
import { endpoints } from './endpoints';
import type { GuestRegisterRequest, RegisterRequest, RegisterResponse } from './types';

/** POST /api/auth/register — регистрация/авторизация по подписанным launch params. */
export async function register(launchParams: string): Promise<RegisterResponse> {
    const request: RegisterRequest = { launchParams };
    return apiRequest<RegisterResponse>(endpoints.auth.register, {
        method: 'POST',
        body: request,
        auth: false,
    });
}

/** POST /api/auth/guest — вход браузерного игрока по ссылке/нику профиля ВК. */
export async function registerGuest(profile: string): Promise<RegisterResponse> {
    const request: GuestRegisterRequest = { profile };
    return apiRequest<RegisterResponse>(endpoints.auth.guest, {
        method: 'POST',
        body: request,
        auth: false,
    });
}