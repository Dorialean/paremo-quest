import { useEffect, useState } from 'react';
import bridge from '@vkontakte/vk-bridge';

export type VkAppearance = 'light' | 'dark';

interface VkConfigEvent {
    detail?: {
        data?: {
            appearance?: string;
        };
    };
}

function normalizeAppearance(value: unknown): VkAppearance | null {
    if (value === 'dark' || value === 'light') {
        return value;
    }
    return null;
}

function systemAppearance(): VkAppearance {
    if (typeof window !== 'undefined' && window.matchMedia?.('(prefers-color-scheme: dark)').matches) {
        return 'dark';
    }
    return 'light';
}

/**
 * Тема оформления ВКонтакте.
 *
 * VK передаёт актуальную схему в событии `VKWebAppUpdateConfig`
 * (и в `VKWebAppGetConfig`). Слушаем событие и дополнительно выставляем
 * `data-theme` на <html>, чтобы работали наши CSS-переменные из theme.css.
 * Вне клиента VK откатываемся на системную тему.
 */
export function useAppearance(): VkAppearance {
    const [appearance, setAppearance] = useState<VkAppearance>(systemAppearance);

    useEffect(() => {
        const apply = (next: VkAppearance): void => {
            setAppearance(next);
            document.documentElement.setAttribute('data-theme', next);
        };

        // Стартовое значение из системы — сразу на <html>.
        apply(appearance);

        const handler = (event: VkConfigEvent): void => {
            const next = normalizeAppearance(event.detail?.data?.appearance);
            if (next) {
                apply(next);
            }
        };

        try {
            bridge.subscribe(handler as (e: { detail: unknown }) => void);
        } catch {
            // Вне клиента VK подписка недоступна — остаёмся на системной теме.
        }

        // Просим VK прислать конфиг (в клиенте ответит событием UpdateConfig).
        void bridge.send('VKWebAppGetConfig').catch(() => undefined);

        return () => {
            try {
                bridge.unsubscribe(handler as (e: { detail: unknown }) => void);
            } catch {
                // игнорируем
            }
        };
        // appearance в зависимостях не нужен: эффект должен выполниться один раз.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    return appearance;
}
