import { useEffect, useState } from 'react';

/**
 * Таймер до заданного UTC-момента. Вызывается каждую секунду.
 * Окончательное решение об истечении брони всегда принимает сервер —
 * здесь только визуальный отсчёт.
 */
export function useCountdown(expiresAtIso: string | null): number {
    const expiresAt = expiresAtIso ? new Date(expiresAtIso).getTime() : null;

    const compute = (): number => {
        if (expiresAt === null || Number.isNaN(expiresAt)) return 0;
        return Math.max(0, expiresAt - Date.now());
    };

    const [msLeft, setMsLeft] = useState<number>(compute);

    useEffect(() => {
        if (expiresAt === null || Number.isNaN(expiresAt)) {
            setMsLeft(0);
            return;
        }
        // Немедленно обновляем при смене цели.
        setMsLeft(compute);

        const id = window.setInterval(() => setMsLeft(compute), 1000);
        return () => window.clearInterval(id);
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [expiresAt]);

    return msLeft;
}