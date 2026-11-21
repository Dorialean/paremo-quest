import { apiRequest } from './client';
import { endpoints } from './endpoints';
import type { RegisterRequest, RegisterResponse } from './types';

/** POST /api/auth/register — регистрация/авторизация по подписанным launch params. */
export async function register(launchParams: string): Promise<RegisterResponse> {
    const request: RegisterRequest = { launchParams };
    return apiRequest<RegisterResponse>(endpoints.auth.register, {
        method: 'POST',
        body: request,
        auth: false,
    });
}