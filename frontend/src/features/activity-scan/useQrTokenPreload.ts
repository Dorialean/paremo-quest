import { useEffect, useRef } from 'react';
import { extractQrTokenFromUrl, storeQrToken } from './qrToken';

/**
 * При старте приложения сохраняет qrToken из URL в sessionStorage.
 * Выполняется один раз до завершения авторизации, чтобы после
 * перезагрузки/ремаунта токен не потерялся.
 */
export function useQrTokenPreload(): void {
    const doneRef = useRef(false);

    useEffect(() => {
        if (doneRef.current) return;
        doneRef.current = true;

        const token = extractQrTokenFromUrl();
        if (token) {
            storeQrToken(token);
            // Чистим URL от токена, чтобы случайный ремаунт не сохранил его повторно.
            try {
                const url = new URL(window.location.href);
                url.searchParams.delete('qr');
                url.searchParams.delete('qrToken');

                // Убираем qr и из hash (#qr=...), оставляя остальную часть hash.
                const rawHash = window.location.hash.replace(/^#/, '');
                if (rawHash) {
                    const hashParams = new URLSearchParams(rawHash.startsWith('?') ? rawHash.slice(1) : rawHash);
                    hashParams.delete('qr');
                    hashParams.delete('qrToken');
                    url.hash = hashParams.toString();
                }

                window.history.replaceState({}, '', url.toString());
            } catch {
                // игнорируем
            }
        }
    }, []);
}