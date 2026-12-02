import { useCallback, useMemo, useState } from 'react';
import { readQrToken } from '../activity-scan/qrToken';

const ONBOARDING_KEY = 'pq.onboarded';

/**
 * Первый запуск: показываем знакомство. "Начать игру" — не постоянная
 * вкладка, это лишь кнопка перехода после онбординга.
 *
 * Флаг сохранения:
 * - основной источник — localStorage (переживает перезагрузку webview в рамках клиента VK);
 * - если пользователь пришёл по диплинку с QR-кодом (?qr=... / #qr=...),
 *   онбординг пропускаем: цель визита — сразу получить баллы, а не читать вступление.
 */
export function useOnboarding(): {
    isFirstLaunch: boolean;
    completeOnboarding: () => void;
} {
    const arrivedWithQr = useMemo(() => readQrToken() !== null, []);

    const [isFirstLaunch, setIsFirstLaunch] = useState<boolean>(() => {
        if (arrivedWithQr) {
            return false;
        }
        try {
            return window.localStorage.getItem(ONBOARDING_KEY) !== '1';
        } catch {
            return true;
        }
    });

    const completeOnboarding = useCallback(() => {
        try {
            // Флаг «онбординг пройден» — чтобы не показывать при следующих открытиях.
            window.localStorage.setItem(ONBOARDING_KEY, '1');
        } catch {
            // localStorage может быть недоступен (частный режим / ограничения webview).
        }
        setIsFirstLaunch(false);
    }, []);

    return { isFirstLaunch, completeOnboarding };
}
