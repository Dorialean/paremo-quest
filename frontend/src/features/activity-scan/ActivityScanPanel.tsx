import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Group, Placeholder, Spinner } from '@vkontakte/vkui';
import { scanActivity } from '../../api/activities';
import type { ApiError, ScanQrResponse } from '../../api/types';
import { pluralPoints } from '../../shared/format';
import { scanOutcomeTitle, scanStatusText } from '../../shared/statusText';
import { clearQrToken, readQrToken } from './qrToken';

type ScanPhase = 'idle' | 'scanning' | 'done' | 'network-error';

/**
 * Автоматический скан задания после авторизации. Если на старте приложения
 * был qrToken (из URL), отправляем его без дополнительной кнопки. При сетевой
 * ошибке токен НЕ удаляем и показываем «Повторить». Гонку на ремаунте
 * предотвращаем через AbortController и очистку токена только после успеха.
 */
export function ActivityScanPanel() {
    const [phase, setPhase] = useState<ScanPhase>('idle');
    const [pendingToken, setPendingToken] = useState<string | null>(null);
    const [result, setResult] = useState<ScanQrResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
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

    if (phase === 'idle') {
        return null;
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
                        <Button size="l" onClick={handleRetry}>
                            Повторить
                        </Button>
                    }
                >
                    {error ? error.message : 'Проверьте соединение.'}
                </Placeholder>
            </Group>
        );
    }

    if (phase === 'done' && result) {
        return (
            <Group>
                <Placeholder header={scanOutcomeTitle(result.status)}>
                    <div>{scanStatusText(result.status, result.pointsAwarded)}</div>
                    {result.success && result.pointsAwarded > 0 ? (
                        <div style={{ marginTop: 8 }}>
                            Новый баланс: {result.newBalance} {pluralPoints(result.newBalance)}
                        </div>
                    ) : null}
                </Placeholder>
            </Group>
        );
    }

    return null;
}