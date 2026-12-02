import { useMemo } from 'react';

export type VkPlatform = 'ios' | 'android' | 'vkcom';

interface PlatformInfo {
    /** Платформа для VKUI (влияет на высоту PanelHeader, анимации, тач-жесты). */
    platform: VkPlatform;
    /** Мы внутри WebView клиента VK (а не в обычном браузере). */
    isWebView: boolean;
    /** iOS-устройство — для точечных фиксов касаний. */
    isIos: boolean;
}

function detectPlatform(userAgent: string): VkPlatform {
    if (/iPhone|iPad|iPod/i.test(userAgent)) {
        return 'ios';
    }
    if (/Android/i.test(userAgent)) {
        return 'android';
    }
    return 'vkcom';
}

/**
 * Определяет платформу для ConfigProvider.
 *
 * iOS WKWebView в клиенте ВК ведёт себя иначе, чем Android/desktop:
 * другие высоты шапки, другие тач-события. Явная передача platform/isWebView
 * в ConfigProvider убирает часть таких расхождений.
 */
export function useVkPlatform(): PlatformInfo {
    return useMemo<PlatformInfo>(() => {
        if (typeof navigator === 'undefined') {
            return { platform: 'vkcom', isWebView: false, isIos: false };
        }

        const ua = navigator.userAgent;
        const platform = detectPlatform(ua);

        // В клиенте ВК webview содержит характерные маркеры; вне его — обычный
        // браузер. Точную проверку делает VK Bridge, но для UI-подсказок
        // достаточно UA: VKAndroidApp / VKApp / [VK].
        const isWebView = /VKAndroidApp|VKApp|\[VK\]|vk\.com/i.test(ua) || platform !== 'vkcom';

        return { platform, isWebView, isIos: platform === 'ios' };
    }, []);
}
