import { useState } from 'react';
import {
    ConfigProvider,
    AdaptivityProvider,
    AppRoot,
    SplitLayout,
    SplitCol,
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
                    <View activePanel="loading">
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
                    <View activePanel="auth-error">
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
                                    <a href="https://vk.com/app54935733" target="_blank" rel="noopener noreferrer">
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

    // Онбординг показываем ПОВЕРХ вкладки «Задания», но не блокируем приложение:
    // раньше отдельный View перекрывал контент, и на части мобильных webview
    // кнопка «Начать игру» не получала тап. Теперь это обычный блок в потоке.
    const panelContent = (tab: Tab) => {
        switch (tab) {
            case 'tasks':
                return (
                    <>
                        {isFirstLaunch ? <Onboarding onStart={completeOnboarding} /> : null}
                        <DashboardPanel />
                    </>
                );
            case 'shop':
                return <StorePanel />;
            case 'rules':
                return <Rules />;
        }
    };

    return (
        <SplitLayout style={{ maxWidth: 640, margin: '0 auto' }}>
            <SplitCol>
                <View activePanel="main">
                    <Panel id="main">
                        <PanelHeader>ParemoQuest</PanelHeader>
                        {/* Стартовый скан задания (авто-запуск при наличии qrToken). */}
                        {activeTab === 'tasks' ? <ActivityScanPanel /> : null}
                        {panelContent(activeTab)}
                    </Panel>
                </View>
            </SplitCol>
            <Tabbar>
                <TabbarItem
                    selected={activeTab === 'tasks'}
                    onClick={() => setActiveTab('tasks')}
                    text="Задания"
                    label="Задания"
                />
                <TabbarItem
                    selected={activeTab === 'shop'}
                    onClick={() => setActiveTab('shop')}
                    text="Магазин"
                    label="Магазин"
                />
                <TabbarItem
                    selected={activeTab === 'rules'}
                    onClick={() => setActiveTab('rules')}
                    text="Правила"
                    label="Правила"
                />
            </Tabbar>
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