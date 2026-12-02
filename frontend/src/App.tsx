import { useState } from 'react';
import {
    ConfigProvider,
    AdaptivityProvider,
    AppRoot,
    SplitLayout,
    SplitCol,
    Epic,
    View,
    Panel,
    PanelHeader,
    Tabbar,
    TabbarItem,
    Placeholder,
    Button,
    Spinner,
} from '@vkontakte/vkui';
import '@vkontakte/vkui/dist/vkui.css';

import { AuthProvider, useAuth } from './auth';
import { useOnboarding } from './features/onboarding/useOnboarding';
import { Onboarding } from './features/onboarding/Onboarding';
import { useQrTokenPreload } from './features/activity-scan/useQrTokenPreload';
import { ActivityScanPanel } from './features/activity-scan/ActivityScanPanel';
import { DashboardPanel } from './features/dashboard/DashboardPanel';
import { StorePanel } from './features/store/StorePanel';
import { Rules } from './features/rules/Rules';
import { apiErrorText } from './shared/statusText';

type Tab = 'tasks' | 'shop' | 'rules';

/**
 * View без анимации переключения панелей.
 *
 * ВАЖНО: в Android WebView анимация VKUI может не прислать `animationend`.
 * Тогда на .vkuiView__panel остаётся класс `vkuiView--animated`, а с ним —
 * `pointer-events: none` и `position: fixed`. В результате ВЕСЬ контент внутри
 * View перестаёт принимать тапы, тогда как Tabbar (он вне View) продолжает
 * работать. Поэтому анимацию панелей отключаем явно.
 */
const NO_ANIMATED_VIEW_PROPS = { animated: false } as const;

function Main() {
    const { phase, error, login } = useAuth();
    const { isFirstLaunch, completeOnboarding } = useOnboarding();
    const [activeTab, setActiveTab] = useState<Tab>('tasks');

    // Сохранить qrToken из URL в sessionStorage до авторизации (один раз).
    useQrTokenPreload();

    if (phase === 'initializing') {
        return (
            <SplitLayout>
                <SplitCol>
                    <View activePanel="loading" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="loading">
                            <Placeholder>
                                <Spinner size="large" aria-label="Входим в приложение…" />
                            </Placeholder>
                        </Panel>
                    </View>
                </SplitCol>
            </SplitLayout>
        );
    }

    if (phase === 'error') {
        return (
            <SplitLayout>
                <SplitCol>
                    <View activePanel="auth-error" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="auth-error">
                            <Placeholder
                                header="Не удалось войти"
                                action={
                                    <Button size="l" onClick={() => void login()}>
                                        Попробовать снова
                                    </Button>
                                }
                            >
                                <div>{apiErrorText(error)}</div>
                                {/* Приложение рассчитано на запуск внутри клиента ВКонтакте.
                                    Вне VK launch params (и подпись) недоступны — подсказываем путь. */}
                                <div style={{ marginTop: 12 }}>
                                    Откройте приложение через клиент ВКонтакте, а не через браузер:
                                    «Сервисы» → ParemoQuest.
                                </div>
                                <div style={{ marginTop: 12 }}>
                                    <a href="https://vk.ru/app54935733" target="_blank" rel="noopener noreferrer">
                                        Открыть приложение во ВКонтакте
                                    </a>
                                </div>
                            </Placeholder>
                        </Panel>
                    </View>
                </SplitCol>
            </SplitLayout>
        );
    }

    return (
        <SplitLayout style={{ maxWidth: 640, margin: '0 auto' }}>
            <SplitCol>
                {/* Epic корректно резервирует место под Tabbar (padding-bottom)
                    и держит View как историю, а не как единственную панель. */}
                <Epic
                    activeStory={activeTab}
                    tabbar={
                        <Tabbar>
                            {/* Подпись задаётся ТОЛЬКО через children: передача ещё и
                                `text` дублирует надпись (VKUI рендерит оба слота). */}
                            <TabbarItem
                                selected={activeTab === 'tasks'}
                                onClick={() => setActiveTab('tasks')}
                            >
                                Задания
                            </TabbarItem>
                            <TabbarItem
                                selected={activeTab === 'shop'}
                                onClick={() => setActiveTab('shop')}
                            >
                                Магазин
                            </TabbarItem>
                            <TabbarItem
                                selected={activeTab === 'rules'}
                                onClick={() => setActiveTab('rules')}
                            >
                                Правила
                            </TabbarItem>
                        </Tabbar>
                    }
                >
                    <View id="tasks" activePanel="tasks" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="tasks">
                            <PanelHeader>ParemoQuest</PanelHeader>
                            {/* Онбординг — обычный блок в потоке (не отдельный View).
                                Сканирование задания — кнопкой ВНУТРИ приложения. */}
                            {isFirstLaunch ? <Onboarding onStart={completeOnboarding} /> : null}
                            <ActivityScanPanel />
                            <DashboardPanel />
                        </Panel>
                    </View>

                    <View id="shop" activePanel="shop" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="shop">
                            <PanelHeader>Магазин</PanelHeader>
                            <StorePanel />
                        </Panel>
                    </View>

                    <View id="rules" activePanel="rules" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="rules">
                            <PanelHeader>Правила</PanelHeader>
                            <Rules />
                        </Panel>
                    </View>
                </Epic>
            </SplitCol>
        </SplitLayout>
    );
}

export default function App() {
    return (
        <ConfigProvider>
            <AdaptivityProvider>
                <AppRoot>
                    <AuthProvider>
                        <Main />
                    </AuthProvider>
                </AppRoot>
            </AdaptivityProvider>
        </ConfigProvider>
    );
}
