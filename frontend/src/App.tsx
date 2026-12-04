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
import { Icon24GameOutline, Icon24GiftOutline, Icon24InfoCircleOutline } from '@vkontakte/icons';
import '@vkontakte/vkui/dist/vkui.css';
import './theme/theme.css';

import { AuthProvider, useAuth } from './auth';
import { BrowserLogin } from './features/auth/BrowserLogin';
import { useOnboarding } from './features/onboarding/useOnboarding';
import { Onboarding } from './features/onboarding/Onboarding';
import { PlayerProvider } from './features/player/PlayerProvider';
import { ScanProvider } from './features/activity-scan/ScanProvider';
import { useQrTokenPreload } from './features/activity-scan/useQrTokenPreload';
import { DashboardPanel } from './features/dashboard/DashboardPanel';
import { StorePanel } from './features/store/StorePanel';
import { Rules } from './features/rules/Rules';
import { apiErrorText } from './shared/statusText';
import { useAppearance } from './theme/useAppearance';
import { useVkPlatform } from './theme/useVkPlatform';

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
    const { phase, error, session, login, reset } = useAuth();
    const { isFirstLaunch, completeOnboarding } = useOnboarding();
    const [activeTab, setActiveTab] = useState<Tab>('tasks');

    // Сохранить qrToken из URL в sessionStorage до авторизации (один раз).
    useQrTokenPreload();

    // 'idle' — первый рендер до авто-восстановления сессии; 'authenticated'
    // без session теоретически невозможен, но не пускаем дальше без токена.
    // Без этой проверки PlayerProvider монтируется раньше, чем AuthProvider
    // выставит токен, и GET /api/players/me уходит без Authorization (401/цикл).
    if (phase === 'idle' || phase === 'initializing' || (phase === 'authenticated' && !session)) {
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

    // Вне клиента ВК и без сохранённой сессии — вход по ссылке/нику профиля.
    if (phase === 'unauthenticated') {
        return (
            <SplitLayout style={{ maxWidth: 640, margin: '0 auto' }}>
                <SplitCol>
                    <View activePanel="login" {...NO_ANIMATED_VIEW_PROPS}>
                        <Panel id="login">
                            <PanelHeader>ParemoQuest</PanelHeader>
                            <BrowserLogin />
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
        <PlayerProvider>
            <ScanProvider>
                <SplitLayout style={{ maxWidth: 640, margin: '0 auto' }}>
                    <SplitCol>
                        {/* Epic корректно резервирует место под Tabbar и держит View как историю.
                            Tabbar mode="vertical": иконка над подписью, содержимое по центру.
                            Подпись — через проп text (VKUI центрирует её сам), в children только иконка. */}
                        <Epic
                            activeStory={activeTab}
                            tabbar={
                                <Tabbar className="pq-tabbar" mode="vertical">
                                    <TabbarItem
                                        selected={activeTab === 'tasks'}
                                        onClick={() => setActiveTab('tasks')}
                                        text="Задания"
                                    >
                                        <Icon24GameOutline />
                                    </TabbarItem>
                                    <TabbarItem
                                        selected={activeTab === 'shop'}
                                        onClick={() => setActiveTab('shop')}
                                        text="Магазин"
                                    >
                                        <Icon24GiftOutline />
                                    </TabbarItem>
                                    <TabbarItem
                                        selected={activeTab === 'rules'}
                                        onClick={() => setActiveTab('rules')}
                                        text="Правила"
                                    >
                                        <Icon24InfoCircleOutline />
                                    </TabbarItem>
                                </Tabbar>
                            }
                        >
                            <View id="tasks" activePanel="tasks" {...NO_ANIMATED_VIEW_PROPS}>
                                <Panel id="tasks">
                                    <PanelHeader
                                        after={
                                            session?.kind === 'guest' ? (
                                                <span className="pq-session">
                                                    <span className="pq-session__login">
                                                        {session.profileSlug ?? 'вход'}
                                                    </span>
                                                    <Button
                                                        mode="tertiary"
                                                        size="s"
                                                        onClick={reset}
                                                    >
                                                        Выйти
                                                    </Button>
                                                </span>
                                            ) : undefined
                                        }
                                    >
                                        ParemoQuest
                                    </PanelHeader>
                                    {/* Пока онбординг не пройден — показываем ТОЛЬКО его,
                                        без Hero-блока с балансом, чтобы не было двух экранов сразу. */}
                                    {isFirstLaunch ? (
                                        <Onboarding onStart={completeOnboarding} />
                                    ) : (
                                        <DashboardPanel />
                                    )}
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
            </ScanProvider>
        </PlayerProvider >
    );
}

export default function App() {
    const appearance = useAppearance();
    const { platform, isWebView } = useVkPlatform();

    // platform/isWebView важны для iOS: VKUI по-разному считает высоту шапки
    // и обрабатывает тач-жесты в WKWebView и в обычном браузере.
    return (
        <ConfigProvider appearance={appearance} platform={platform} isWebView={isWebView}>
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
