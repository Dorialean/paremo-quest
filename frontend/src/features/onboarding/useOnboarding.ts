import { useCallback, useState } from 'react';

const ONBOARDING_KEY = 'pq.onboarded';

/**
 * Первый запуск: показываем знакомство. "Начать игру" — не постоянная
 * вкладка, это лишь кнопка перехода после онбординга.
 */
export function useOnboarding(): {
    isFirstLaunch: boolean;
    completeOnboarding: () => void;
} {
    const [isFirstLaunch, setIsFirstLaunch] = useState<boolean>(() => {
        try {
            return window.localStorage.getItem(ONBOARDING_KEY) !== '1';
        } catch {
            return true;
        }
    });

    const completeOnboarding = useCallback(() => {
        try {
            window.localStorage.setItem(ONBOARDING_KEY, '1');
        } catch {
            // игнорируем недоступность localStorage
        }
        setIsFirstLaunch(false);
    }, []);

    return { isFirstLaunch, completeOnboarding };
}