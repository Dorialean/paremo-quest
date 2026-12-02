import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Group, Placeholder, Snackbar, Spinner } from '@vkontakte/vkui';
import { scanActivity } from '../../api/activities';
import type { ApiError, ScanQrResponse } from '../../api/types';
import { pluralPoints } from '../../shared/format';
import { scanOutcomeTitle, scanStatusText } from '../../shared/statusText';
import { openCodeReader } from '../../vk/bridge';
import { clearQrToken, readQrToken, storeQrToken, tokenFromScannedText } from './qrToken';

type ScanPhase = 'idle' | 'scanning' | 'done' | 'network-error';

/**
 * Скан задания. Работает в двух режимах:
 * 1) Автоматический — при старте из deep-link (?qr=...) токен уже есть в URL,
 *    после авторизации отправляем его без действий пользователя.
 * 2) Ручной — кнопка «Сканировать QR-код» открывает НАТИВНЫЙ сканер VK
 *    (VKWebAppOpenCodeReader) поверх приложения. Пользователь не покидает
 *    Mini App, что обходит проблему редиректа m.vk.ru/... на Android.
 */
export function ActivityScanPanel() {
    const [phase, setPhase] = useState<ScanPhase>('idle');
    const [pendingToken, setPendingToken] = useState<string | null>(null);
    const [result, setResult] = useState<ScanQrResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const [reading, setReading] = useState(false);
    const [notice, setNotice] = useState<string | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const runScan = useCallback(async (token: string) => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setPhase('scanning');
        setError(null);
        setResult(null);

        try {
            const response = await scanActivity(token, controller.signal);
            setResult(response);
            setPhase('done');
            // Успешная доставка — токен можно удалить, чтобы ремаунт не повторял.
            clearQrToken();
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                return;
            }
            // Сетевая ошибка и прочее — храним токен для повтора.
            setError(err as ApiError);
            setPhase('network-error');
        }
    }, []);

    // Стартовый скан: берём отложенный токен и отправляем после авторизации.
    useEffect(() => {
        const token = readQrToken();
        if (!token) {
            setPhase('idle');
            return;
        }
        setPendingToken(token);

        // Дожидаемся, пока авторизация в приложении завершилась.
        const waitForAuth = async (): Promise<void> => {
            while (!window.__PAREVO_AUTHED__) {
                await new Promise((r) => setTimeout(r, 150));
            }
        };

        void waitForAuth().then(() => {
            if (abortRef.current?.signal.aborted) return;
            void runScan(token);
        });

        return () => abortRef.current?.abort();
    }, [runScan]);

    const handleRetry = useCallback(() => {
        if (pendingToken) {
            void runScan(pendingToken);
        }
    }, [pendingToken, runScan]);

    /** Открывает нативный сканер VK и сразу отправляет считанный токен. */
    const handleScan = useCallback(async () => {
        if (reading) return;
        setReading(true);
        setNotice(null);
        try {
            const scanned = await openCodeReader();
            if (scanned === null) {
                // Пользователь отменил или сканер недоступен вне клиента VK.
                setNotice('Сканер недоступен. Откройте приложение в клиенте ВКонтакте.');
                return;
            }

            const token = tokenFromScannedText(scanned);
            if (!token) {
                setNotice('В этом QR-коде нет кода задания.');
                return;
            }

            setPendingToken(token);
            storeQrToken(token);
            void runScan(token);
        } catch {
            setNotice('Не удалось открыть сканер. Попробуйте ещё раз.');
        } finally {
            setReading(false);
        }
    }, [reading, runScan]);

    const closeNotice = useCallback(() => setNotice(null), []);

    const scanButton = (label: string) => (
        <Button size="l" loading={reading} disabled={reading} onClick={() => void handleScan()}>
            {label}
        </Button>
    );

    const snackbar = notice ? (
        <Snackbar onClose={closeNotice} layout="vertical">
            {notice}
        </Snackbar>
    ) : null;

    if (phase === 'idle') {
        return (
            <Group>
                <Placeholder
                    header="Сканируйте QR-код задания"
                    action={scanButton('Сканировать QR-код')}
                >
                    Наведите камеру на QR-код в зоне активности, чтобы получить баллы.
                </Placeholder>
                {snackbar}
            </Group>
        );
    }

    if (phase === 'scanning') {
        return (
            <Group>
                <Placeholder>
                    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 12 }}>
                        <Spinner size="large" />
                        <div>Обрабатываем QR-код…</div>
                    </div>
                </Placeholder>
            </Group>
        );
    }

    if (phase === 'network-error') {
        return (
            <Group>
                <Placeholder
                    header="Не удалось обработать QR"
                    action={
                        <div style={{ display: 'flex', gap: 8 }}>
                            <Button size="l" mode="secondary" onClick={() => void handleScan()}>
                                Сканировать снова
                            </Button>
                            <Button size="l" onClick={handleRetry}>
                                Повторить
                            </Button>
                        </div>
                    }
                >
                    {error ? error.message : 'Проверьте соединение.'}
                </Placeholder>
                {snackbar}
            </Group>
        );
    }

    if (phase === 'done' && result) {
        return (
            <Group>
                <Placeholder header={scanOutcomeTitle(result.status)} action={scanButton('Сканировать ещё')}>
                    <div>{scanStatusText(result.status, result.pointsAwarded)}</div>
                    {result.success && result.pointsAwarded > 0 ? (
                        <div style={{ marginTop: 8 }}>
                            Новый баланс: {result.newBalance} {pluralPoints(result.newBalance)}
                        </div>
                    ) : null}
                </Placeholder>
                {snackbar}
            </Group>
        );
    }

    return null;
}
