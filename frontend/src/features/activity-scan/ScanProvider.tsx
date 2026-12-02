import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { scanActivity } from '../../api/activities';
import type { ApiError, ScanQrResponse } from '../../api/types';
import { openCodeReaderDetailed } from '../../vk/bridge';
import { clearQrToken, readQrToken, storeQrToken, tokenFromScannedText } from './qrToken';

export type ScanPhase = 'idle' | 'reading' | 'scanning' | 'done' | 'network-error';

interface ScanContextValue {
    phase: ScanPhase;
    result: ScanQrResponse | null;
    error: ApiError | null;
    notice: string | null;
    /** Открыть нативный сканер VK и обработать считанный токен. */
    scan: () => Promise<void>;
    /** Повторить отправку последнего токена (сетевая ошибка). */
    retry: () => void;
    /** Сбросить результат (кнопка «Сканировать ещё»). */
    reset: () => void;
    dismissNotice: () => void;
}

const ScanContext = createContext<ScanContextValue | null>(null);

/**
 * Логика сканирования QR вынесена в провайдер, чтобы её могли запускать
 * и Hero-кнопка «Сканировать QR-код», и панель результата.
 */
export function ScanProvider({ children }: { children: ReactNode }) {
    const [phase, setPhase] = useState<ScanPhase>('idle');
    const [result, setResult] = useState<ScanQrResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const pendingTokenRef = useRef<string | null>(null);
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
            clearQrToken();
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                return;
            }
            setError(err as ApiError);
            setPhase('network-error');
        }
    }, []);

    // Стартовый скан из deep-link (?qr= / #qr=): токен уже в sessionStorage.
    useEffect(() => {
        const token = readQrToken();
        if (!token) {
            return;
        }
        pendingTokenRef.current = token;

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

    const scan = useCallback(async () => {
        setNotice(null);
        setPhase('reading');
        try {
            const result = await openCodeReaderDetailed();

            switch (result.status) {
                case 'ok': {
                    const token = tokenFromScannedText(result.code);
                    if (!token) {
                        setNotice('В этом QR-коде нет кода задания.');
                        setPhase('idle');
                        return;
                    }
                    pendingTokenRef.current = token;
                    storeQrToken(token);
                    await runScan(token);
                    return;
                }
                case 'cancelled':
                    // Пользователь сам закрыл камеру — молчим.
                    setPhase('idle');
                    return;
                case 'unsupported':
                    setNotice(
                        'Сканер не поддерживается этой версией ВКонтакте. Обновите приложение или откройте код через кнопку в боте.',
                    );
                    setPhase('idle');
                    return;
                case 'error':
                    // iOS: чаще всего нет доступа к камере в настройках iPhone
                    // либо VK вернул ошибку сканера. Показываем детали.
                    setNotice(`Не удалось открыть сканер: ${result.details}`);
                    setPhase('idle');
                    return;
            }
        } catch (err) {
            setNotice(`Не удалось открыть сканер: ${describeUnknown(err)}`);
            setPhase('idle');
        }
    }, [runScan]);

    function describeUnknown(err: unknown): string {
        if (err instanceof Error) {
            return err.message || err.name;
        }
        try {
            return JSON.stringify(err);
        } catch {
            return String(err);
        }
    }

    const retry = useCallback(() => {
        const token = pendingTokenRef.current;
        if (token) {
            void runScan(token);
        }
    }, [runScan]);

    const reset = useCallback(() => {
        setPhase('idle');
        setResult(null);
        setError(null);
    }, []);

    const dismissNotice = useCallback(() => setNotice(null), []);

    return (
        <ScanContext.Provider value={{ phase, result, error, notice, scan, retry, reset, dismissNotice }}>
            {children}
        </ScanContext.Provider>
    );
}

export function useScan(): ScanContextValue {
    const context = useContext(ScanContext);
    if (!context) {
        throw new Error('useScan must be used within ScanProvider');
    }
    return context;
}
