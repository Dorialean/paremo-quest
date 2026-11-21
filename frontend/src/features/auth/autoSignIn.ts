import { register } from '../../api/auth';
import { setAccessToken } from '../../api/client';
import { resolveRawLaunchParams } from '../../auth/launchParams';

/**
 * Гарантирует наличие валидного токена для стартового сканирования QR.
 * Используется ActivityScan, чтобы не зависеть от порядка эффектов.
 */
export async function autoSignIn(): Promise<void> {
    // Если авторизация уже прошла — токен установлен, ждём возврата.
    if (window.__PAREVO_AUTHED__) {
        return;
    }
    const raw = await resolveRawLaunchParams();
    if (!raw) {
        return;
    }
    const response = await register(raw);
    setAccessToken(response.accessToken);
    window.__PAREVO_AUTHED__ = true;
}